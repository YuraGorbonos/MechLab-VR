using System;
using System.Collections;
using System.Linq;
using SkillForge.Core;
using SkillForge.Demo;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

namespace SkillForge.UI
{
    // Loads the garage and results scenes next to the operator scene and moves the XR rig from one to the other.
    public sealed class SessionScenes
    {
        private const string GarageSceneName = "ClientScene";
        private const string ResultsSceneName = "ResultsScene";

        public bool IsGarageLoaded => SceneManager.GetSceneByName(GarageSceneName).isLoaded;

        public bool IsResultsLoaded => SceneManager.GetSceneByName(ResultsSceneName).isLoaded;

        public IEnumerator LoadGarage()
        {
            yield return SceneManager.LoadSceneAsync(GarageSceneName, LoadSceneMode.Additive);
            yield return null;
        }

        public IEnumerator UnloadGarage()
        {
            var garage = SceneManager.GetSceneByName(GarageSceneName);
            if (garage.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(garage);
            }
        }

        public DemoTaskSpace FindTaskSpace()
        {
            return Find<DemoTaskSpace>(SceneManager.GetSceneByName(GarageSceneName));
        }

        // Replaces the garage with the results scene, keeping the player's rig, input and event system.
        public IEnumerator ShowResults(SessionReport report, Action returnToMenu, Action<string> fail)
        {
            var garage = SceneManager.GetSceneByName(GarageSceneName);
            var rig = Find<XROrigin>(garage);
            if (rig == null || rig.Camera == null || !Application.CanStreamedLevelBeLoaded(ResultsSceneName))
            {
                fail("Не удалось открыть сцену результатов.");
                yield break;
            }

            yield return SceneManager.LoadSceneAsync(ResultsSceneName, LoadSceneMode.Additive);

            var results = SceneManager.GetSceneByName(ResultsSceneName);
            var view = Find<SessionResultsView>(results);
            if (view == null)
            {
                yield return SceneManager.UnloadSceneAsync(results);
                fail("Экран результатов отсутствует.");
                yield break;
            }

            foreach (var root in garage.GetRootGameObjects())
            {
                if (root == rig.transform.root.gameObject || root.GetComponent<EventSystem>() != null ||
                    root.GetComponent<XRInteractionManager>() != null)
                {
                    SceneManager.MoveGameObjectToScene(root, results);
                }
            }

            SceneManager.SetActiveScene(results);
            view.Show(report, rig.Camera.transform, rig.transform.position.y, returnToMenu);
            yield return SceneManager.UnloadSceneAsync(garage);
        }

        public IEnumerator UnloadAll(Scene home)
        {
            yield return UnloadGarage();

            var results = SceneManager.GetSceneByName(ResultsSceneName);
            if (results.isLoaded)
            {
                SceneManager.SetActiveScene(home);
                yield return SceneManager.UnloadSceneAsync(results);
            }
        }

        private static T Find<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects()
                .Select(root => root.GetComponentInChildren<T>())
                .FirstOrDefault(component => component != null);
        }
    }
}
