#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace VillaDelChef.Core.Editor
{
    public class RunMaestriaTestRunner
    {
        private static int exitCode = 0;
        private static bool finished = false;

        [MenuItem("Tools/Villa del Chef/Run Maestria Experiment Test (Batch)", priority = 99)]
        public static void RunBatch()
        {
            RunAndExit();
        }

        public static void RunAndExit()
        {
            Debug.Log("=== Iniciando ejecución de RecetaExperimental_SeGuardaYNoSeRedescubreAlRecargar ===");

            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            var runner = api.GetRunner();

            var filter = new Filter();
            filter.categoryFilter = new[] { "QA_MAESTRIA" };
            filter.testNameFilter = new[] { "RecetaExperimental_SeGuardaYNoSeRedescubreAlRecargar" };

            var callbacks = new ExecutionCallbacks();
            callbacks.testRunStarted += e => Debug.Log($"Test run started: {e.totalTestCount} tests");
            callbacks.testStarted += e => Debug.Log($"Test started: {e.test.fullName}");
            callbacks.testFinished += result =>
            {
                Debug.Log($"Test finished: {result.test.fullName} -> {result.resultState} {result.message}");
                if (result.resultState != NUnit.Framework.Interfaces.ResultState.Success)
                {
                    exitCode = 1;
                    Debug.LogError($"TEST FAILED: {result.test.fullName} - {result.message}");
                }
            };
            callbacks.executionFinished += result =>
            {
                Debug.Log($"Execution finished: passed={result.passedCount}, failed={result.failedCount}");
                if (result.failedCount > 0) exitCode = 1;
                finished = true;
            };

            runner.Execute(filter, callbacks);

            // Poll until finished (Unity batchmode doesn't pump the main loop automatically,
            // but ExecutionCallbacks run on the main thread via coroutine; we need to pump).
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (finished)
            {
                EditorApplication.update -= Poll;
                Debug.Log($"=== Finalizando con exit code {exitCode} ===");
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
#endif
