using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TeleporterPylon : WarpPylon
{
    public override void OnActivation()
    {
        Main.LoadedFromHub = true;
        Main.CanvasManager.Play();
    }
}
