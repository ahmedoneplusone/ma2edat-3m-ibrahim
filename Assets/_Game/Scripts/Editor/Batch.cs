using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// The cloud compile check's entry point: runs the self tests and writes Logs/selftest.txt. It builds nothing and
    /// renders nothing, so it can never produce an ipa and it never needs a graphics device: the GameCI runner starts
    /// Unity with -nographics, which replaces the GPU with a null device, and anything that draws a frame fails there.
    /// The screens are rendered by a second, direct editor run in the workflow (Maeda.EditorTools.Shots.CommandLine).
    /// Unity -batchmode -projectPath . -executeMethod Maeda.EditorTools.Batch.Verify
    /// </summary>
    public static class Batch
    {
        public static void Verify()
        {
            Directory.CreateDirectory("Logs");
            BlurCheck.Run(good => EditorApplication.Exit(good ? 0 : 1));
        }
    }
}
