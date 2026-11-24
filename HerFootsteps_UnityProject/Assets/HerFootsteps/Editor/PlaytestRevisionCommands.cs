using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace HerFootsteps.Editor
{
    [InitializeOnLoad]
    public static class PlaytestRevisionCommands
    {
        static PlaytestRevisionCommands()=>EditorApplication.update+=Poll;
        static void Poll()
        {
            const string path="Library/HerFootsteps/Revision.request";
            if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(path))return;
            string command;
            try{command=File.ReadAllText(path).Trim();File.Delete(path);}
            catch(IOException){return;}
            try
            {
                switch(command)
                {
                    case "audit":PlaytestRevisionAudit.Audit();break;
                    case "validate":PlaytestRevisionAudit.Validate();break;
                    case "repair":PlaytestRevisionAudit.RepairShelters();break;
                    case "hud":PlaytestRevisionSetup.PolishHud();break;
                    case "tune":PlaytestRevisionSetup.TuneLightPresentation();break;
                    case "tests":PlaytestRevisionTestRunner.RunFeatures();break;
                    case "light-test":PlaytestRevisionTestRunner.RunLightCheck();break;
                    case "play":PlaytestRevisionLiveCheck.Play();break;
                    default:throw new Exception("Unknown revision command: "+command);
                }
                File.AppendAllText("Logs/PlaytestRevision-commands.txt",command+" completed\n");
            }
            catch(Exception e){File.AppendAllText("Logs/PlaytestRevision-commands.txt",command+": "+e+"\n");Debug.LogException(e);}
        }
    }
}
