using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
namespace HerFootsteps.Editor
{
    [InitializeOnLoad]
    public static class PlaytestRevisionTestRunner
    {
        static TestRunnerApi runner;
        static PlaytestRevisionTestRunner(){if(SessionState.GetBool("HF.Revision.Tests",false)) Register();}
        static void Register(){runner=ScriptableObject.CreateInstance<TestRunnerApi>();runner.RegisterCallbacks(new Results());}
        [MenuItem("Her Footsteps/Presentation/Test Playtest Revision")]
        public static void Run(){SessionState.SetBool("HF.Revision.Tests",true);Register();runner.Execute(new ExecutionSettings(new Filter{testMode=TestMode.PlayMode,testNames=new[]{"HerFootsteps.Tests.PlaytestRevisionTests"}}));}
        [MenuItem("Her Footsteps/Presentation/Test Forest Encounters")]
        public static void RunForest(){SessionState.SetBool("HF.Revision.Tests",true);Register();runner.Execute(new ExecutionSettings(new Filter{testMode=TestMode.PlayMode,testNames=new[]{"HerFootsteps.Tests.ForestEncounterTests"}}));}
        [MenuItem("Her Footsteps/Presentation/Test Survival Features")]
        public static void RunFeatures(){SessionState.SetBool("HF.Revision.Tests",true);Register();runner.Execute(new ExecutionSettings(new Filter{testMode=TestMode.PlayMode,testNames=new[]{"HerFootsteps.Tests.ForestEncounterTests","HerFootsteps.Tests.SurvivalFeatureTests","HerFootsteps.Tests.PlaytestRevisionTests","HerFootsteps.Tests.Milestone7CPlayTests","HerFootsteps.Tests.Milestone7BPlayTests","HerFootsteps.Tests.Milestone6PlayTests"}}));}
        [MenuItem("Her Footsteps/Presentation/Test Recorded Movement")]
        public static void RunMovement(){SessionState.SetBool("HF.Revision.Tests",true);Register();runner.Execute(new ExecutionSettings(new Filter{testMode=TestMode.PlayMode,testNames=new[]{"HerFootsteps.Tests.SurvivalFeatureTests.ReleasingSprintStopsPhysicalTravel","HerFootsteps.Tests.SurvivalFeatureTests.InputReleaseCaptureAndDeviceDisconnect"}}));}
        public static void RunLightCheck(){SessionState.SetBool("HF.Revision.Tests",true);Register();runner.Execute(new ExecutionSettings(new Filter{testMode=TestMode.PlayMode,testNames=new[]{"HerFootsteps.Tests.SurvivalFeatureTests.LightTradeoffsBreathAndHud"}}));}
        sealed class Results:ICallbacks
        {
            public void RunStarted(ITestAdaptor t){} public void TestStarted(ITestAdaptor t){} public void TestFinished(ITestResultAdaptor t){}
            public void RunFinished(ITestResultAdaptor r){Directory.CreateDirectory("Logs");TestRunnerApi.SaveResultToFile(r,"Logs/PlaytestRevision-tests.xml");File.WriteAllText("Logs/PlaytestRevision-tests.txt",$"{r.ResultState}: passed={r.PassCount}, failed={r.FailCount}\n{r.Message}");SessionState.SetBool("HF.Revision.Tests",false);runner.UnregisterCallbacks(this);Object.DestroyImmediate(runner);}
        }
    }
}
