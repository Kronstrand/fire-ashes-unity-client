using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

public class ExternalAppManager : MonoBehaviour
{
    private Process externalAppProcess;
    public string fileName = "fire-ash-server";

    void Start()
    {
        //LaunchExternalApp();
    }

    void OnApplicationQuit()
    {
        //CloseExternalApp();
    }

    public void LaunchExternalApp()
    {
        if (Application.platform != RuntimePlatform.WindowsPlayer && Application.platform != RuntimePlatform.WindowsEditor)
        {
            UnityEngine.Debug.LogError("The server application is only runned on Windows.");
            return;
        }

        string exePath = Path.Combine(Application.streamingAssetsPath, fileName + ".exe");

        if (!File.Exists(exePath))
        {
            UnityEngine.Debug.LogError($"Executable not found at path: {exePath}");
            return;
        }

        try
        {
            externalAppProcess = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = exePath,
                    UseShellExecute = false,
                    CreateNoWindow = true
                },
                EnableRaisingEvents = true
            };

            externalAppProcess.Start();
            UnityEngine.Debug.Log($"External application '{exePath}' launched successfully.");
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"Failed to launch external application: {ex.Message}");
        }
    }

    public void CloseExternalApp()
    {
        if (externalAppProcess == null || externalAppProcess.HasExited) return;

        try
        {
            externalAppProcess.Kill();
            externalAppProcess.Dispose();
            UnityEngine.Debug.Log("External application closed successfully.");
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"Failed to close external application: {ex.Message}");
        }
    }

}
