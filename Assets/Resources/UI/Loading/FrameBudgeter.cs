using System;
using System.Diagnostics;
using System.Threading.Tasks;
using UnityEngine;

public class FrameBudget
{
    private readonly Stopwatch watch = Stopwatch.StartNew();
    private readonly long MaxMS;

    public FrameBudget(long budgetMS = 10)
    {
        MaxMS = budgetMS;
    }

    public Task YieldIfNeeded()
    {
        return watch.ElapsedMilliseconds >= MaxMS ? YieldFrame() : Task.CompletedTask;
    }

    public async Task YieldFrame()
    {
        int frame = Time.frameCount;

        // Loop ensures Unity renders a new frame
        while (Time.frameCount == frame)
        {
            if (!Application.isPlaying)
                throw new OperationCanceledException();

            await Task.Yield();
        }

        UnityEngine.Debug.Log($"({watch.ElapsedMilliseconds} ms) Time since yield".WithColor("#FF6644"));
        watch.Restart();
    }
}