#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    [InitializeOnLoad]
    public static class KitchenAnimationReviewQA
    {
        private const string Waiting = "KitchenAnimationReview.Waiting", Running = "KitchenAnimationReview.Running";
        private static double readyAfter;
        internal static readonly List<string> Results = new List<string>();
        internal static int Errors;
        static KitchenAnimationReviewQA()
        {
            readyAfter = EditorApplication.timeSinceStartup + 5;
            EditorApplication.update += WaitForImport;
            EditorApplication.playModeStateChanged += Changed;
        }
        public static void RunPlayBatch()
        {
            if (Application.productName != "KitchenV4IsolatedQA") throw new InvalidOperationException("Use the isolated QA project");
            SessionState.SetBool(Waiting, true); readyAfter = EditorApplication.timeSinceStartup + 5;
        }
        public static void RunDataBatch()
        {
            if (Application.productName != "KitchenV4IsolatedQA") throw new InvalidOperationException("Use the isolated QA project");
            bool ok = VillaDelChef.Core.Editor.GameDataValidatorEditor.ValidateAllGameData();
            EditorApplication.Exit(ok ? 0 : 1);
        }
        private static void WaitForImport()
        {
            if (!SessionState.GetBool(Waiting, false)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { readyAfter = EditorApplication.timeSinceStartup + 5; return; }
            if (EditorApplication.timeSinceStartup < readyAfter) return;
            SessionState.SetBool(Waiting, false);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.playModeStartScene = null; SessionState.SetBool(Running, true); EditorApplication.EnterPlaymode();
        }
        private static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                Results.Clear(); Errors = 0;
                new GameObject("AnimationReview").AddComponent<KitchenAnimationReviewDriver>().StartReview();
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            { SessionState.SetBool(Running, false); EditorApplication.Exit(SessionState.GetInt("KitchenAnimationReview.Exit", 1)); }
        }
        internal static void Check(bool ok, string detail)
        {
            Results.Add((ok ? "PASS: " : "FAIL: ") + detail);
            if (!ok) Errors++;
        }
        internal static void Finish(Exception exception = null)
        {
            if (exception != null) { Errors++; Results.Add(exception.ToString()); }
            Directory.CreateDirectory("Logs");
            Results.Add("Errors: " + Errors); Results.Add("VERDICT: " + (Errors == 0 ? "PASS" : "FAIL -- see report"));
            File.WriteAllLines("Logs/kitchen_animation_review.log", Results);
            SessionState.SetInt("KitchenAnimationReview.Exit", Errors == 0 ? 0 : 1);
            EditorApplication.ExitPlaymode();
        }
    }

    public sealed class KitchenAnimationReviewDriver : MonoBehaviour
    {
        private readonly List<string> table = new List<string> { "character,outfit,mode,direction,state,maxPhase,uniqueSprites" };
        private readonly List<string> assets = new List<string>();
        public void StartReview() { StartCoroutine(Guard(Review())); }
        private IEnumerator Guard(IEnumerator routine)
        {
            Exception error = null;
            while (true)
            {
                bool more = false; object next = null;
                try { more = routine.MoveNext(); if (more) next = routine.Current; }
                catch (Exception ex) { error = ex; break; }
                if (!more) break;
                yield return next;
            }
            Directory.CreateDirectory("Logs"); File.WriteAllLines("Logs/kitchen_animation_samples.csv", table);
            File.WriteAllLines("Logs/kitchen_animation_assets.tsv", assets);
            KitchenAnimationReviewQA.Finish(error);
        }
        private static void Reset(Animator animator, Vector2 facing)
        {
            animator.Rebind(); animator.Update(0);
            animator.SetFloat("MoveX", facing.x); animator.SetFloat("MoveY", facing.y);
            animator.SetFloat("Speed", 0); animator.SetBool("IsCooking", false);
            animator.SetBool("IsThinking", false); animator.SetBool("IsCarrying", false);
            foreach (string trigger in new[] { "Pickup", "Serve", "Celebrate" }) animator.ResetTrigger(trigger);
            for (int i = 0; i < 6; i++) animator.Update(0.05f);
        }
        private void Sample(CharacterSO character, CharacterOutfit outfit, Animator animator, SpriteRenderer renderer,
            string mode, string direction, string expected, bool mustAdvance)
        {
            float phase = 0; var sprites = new HashSet<Sprite>(); bool entered = false;
            for (int i = 0; i < 24; i++)
            {
                animator.Update(0.05f);
                var info = animator.GetCurrentAnimatorStateInfo(0);
                if (info.IsName(expected)) { entered = true; phase = Mathf.Max(phase, info.normalizedTime); }
                if (renderer.sprite != null) sprites.Add(renderer.sprite);
            }
            string label = character.characterID + "/" + outfit + "/" + mode + "/" + direction;
            table.Add($"{character.characterID},{outfit},{mode},{direction},{expected},{phase.ToString(System.Globalization.CultureInfo.InvariantCulture)},{sprites.Count}");
            KitchenAnimationReviewQA.Check(entered && renderer.sprite != null, label + " enters " + expected + " with a sprite");
            if (mustAdvance) KitchenAnimationReviewQA.Check(phase > 0.8f && sprites.Count > 1, label + " advances instead of restarting (phase=" + phase + ", sprites=" + sprites.Count + ")");
        }
        private IEnumerator Review()
        {
            var directions = new[] { Vector2.down, Vector2.up, Vector2.left, Vector2.right };
            string[] names = { "Down", "Up", "Left", "Right" };
            foreach (var character in Resources.LoadAll<CharacterSO>("Characters").OrderBy(c => c.characterID))
            foreach (CharacterOutfit outfit in Enum.GetValues(typeof(CharacterOutfit)))
            {
                var controller = character.GetAnimator(outfit, false); if (controller == null) continue;
                var go = new GameObject("QA_" + character.characterID + "_" + outfit);
                var appearance = go.AddComponent<CharacterAppearanceController>();
                appearance.ApplyCharacter(character, outfit, false);
                var animator = go.GetComponent<Animator>(); var renderer = go.GetComponent<SpriteRenderer>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                assets.Add(character.characterID + "\t" + outfit + "\t" + AssetDatabase.GetAssetPath(controller));
                foreach (var clip in controller.animationClips.Distinct())
                {
                    var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                    var keys = bindings.SelectMany(binding => AnimationUtility.GetObjectReferenceCurve(clip, binding)).ToArray();
                    KitchenAnimationReviewQA.Check(keys.Length > 0 && keys.All(k => k.value is Sprite),
                        character.characterID + "/" + outfit + "/" + clip.name + " sprite curves are intact");
                }
                for (int direction = 0; direction < directions.Length; direction++)
                {
                    Reset(animator, directions[direction]);
                    Sample(character, outfit, animator, renderer, "Idle", names[direction], "Idle", false);
                    animator.SetFloat("Speed", 1);
                    Sample(character, outfit, animator, renderer, "Walk", names[direction], "Walk", true);
                    animator.SetFloat("Speed", 0); animator.SetBool("IsCooking", true);
                    Sample(character, outfit, animator, renderer, "Cook", names[direction], "Cook", true);
                }
                Reset(animator, Vector2.down); animator.SetBool("IsCarrying", true); animator.SetFloat("Speed", 1);
                Sample(character, outfit, animator, renderer, "Carry", "Down", "Carry", true);
                Reset(animator, Vector2.down); animator.SetBool("IsThinking", true);
                Sample(character, outfit, animator, renderer, "Think", "Down", "Think", true);
                Reset(animator, Vector2.down); animator.SetBool("IsCarrying", true); animator.SetTrigger("Pickup");
                Sample(character, outfit, animator, renderer, "PickupWhileCarrying", "Down", "Pickup", false);
                Reset(animator, Vector2.down); animator.SetTrigger("Serve");
                Sample(character, outfit, animator, renderer, "Serve", "Down", "Serve", false);
                Destroy(go); yield return null;
            }
            foreach (var character in Resources.LoadAll<CharacterSO>("Characters").OrderBy(c => c.characterID))
            {
                var strip = new CharacterAnimationStripQA(character);
                yield return null; yield return null;
                strip.WriteAndDispose(); yield return null;
            }
            var customersRoot = new GameObject("QA_Roster");
            var customers = customersRoot.AddComponent<VillaDelChef.Managers.CustomerManager>(); customers.enabled = false;
            customers.availableFriends = new List<CharacterSO> { Resources.Load<CharacterSO>("Characters/camilo"), Resources.Load<CharacterSO>("Characters/millaray") };
            KitchenAnimationReviewQA.Check(customers.SelectEligibleFriendAppearance() == null, "Characters without own movement frames cannot spawn as gray molds");
            customers.availableFriends = new List<CharacterSO> { Resources.Load<CharacterSO>("Characters/juan") };
            KitchenAnimationReviewQA.Check(customers.SelectEligibleFriendAppearance()?.characterID == "juan", "Juan with movement data remains in the customer pool; visual calibration is tracked separately");
            foreach (string source in new[] { "andres_arica/andres_rbnormal.png", "juan/movimientos.png", "sebas/movimientos.png", "tori/movimientos.png" })
            {
                string path = "Assets/_Projet/Art/Characters/Friends/" + source;
                var review = CharacterSourceReview.Find(path);
                KitchenAnimationReviewQA.Check(review != null, "Legacy source identity has a current SHA-256 review: " + source);
                if (review != null)
                    KitchenAnimationReviewQA.Check(CharacterSourceReview.IsLinkedReview(path) == review.approvedForLink,
                        "Link status respects visual review approval: " + source);
            }
            KitchenAnimationReviewQA.Results.Add("VISUAL ACCEPTANCE: NOT APPROVED. Legacy crop/action issues require calibrated geometry; see KITCHEN_ANIMATION_REVIEW.md.");
            UnityEngine.Object.Destroy(customersRoot);
        }
    }
}
#endif
