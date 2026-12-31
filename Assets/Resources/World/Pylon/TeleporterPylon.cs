using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TeleporterPylon : WarpPylon
{
    public override void OnActivation()
    {
        Main.CanvasManager.Play();
    }
}
