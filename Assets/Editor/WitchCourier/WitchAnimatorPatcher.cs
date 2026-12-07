using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CityCourier.Editor
{
    /// <summary>
    /// Surgically reimports AN_WitchCustomActions.fbx (with updated WuWa dynamic falling & new Witch_WallClimb_Loop)
    /// and patches AC_WitchCourier_Humanoid.controller IN-PLACE (adding WallClimb & WallRun states while keeping
    /// the exact asset GUID intact so ALL 6 scenes on `prepab` automatically receive the new animations with ZERO scene edits!).
    /// </summary>
    public static class WitchAnimatorPatcher
    {
        private const string LocomotionFbx = "Assets/Art/WitchCourier/Models/AN_WitchLocomotion_CC0.fbx";
        private const string CustomActionsFbx = "Assets/Art/WitchCourier/Models/AN_WitchCustomActions.fbx";
        private const string ControllerPath = "Assets/Art/WitchCourier/AC_WitchCourier_Humanoid.controller";

        [MenuItem("Tools/Witch Courier/Patch Animator (WuWa Fall + WallClimb)")]
        public static void PatchAnimatorInPlace()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            var clips = new Dictionary<string, AnimationClip>();
            foreach (string fbxPath in new[] { LocomotionFbx, CustomActionsFbx })
            {
                var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (imp != null && fbxPath == CustomActionsFbx)
                {
                    imp.animationType = ModelImporterAnimationType.Human;
                    imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    imp.importAnimation = true;
                    imp.SaveAndReimport();

                    var defClips = imp.defaultClipAnimations;
                    if (defClips != null && defClips.Length > 0)
                    {
                        for (int i = 0; i < defClips.Length; i++)
                        {
                            var c = defClips[i];
                            bool isLoop = c.name.Contains("Loop") || c.name.Contains("Idle") || c.name.Contains("BroomRide") || c.name.Contains("WallClimb");
                            c.loopTime = isLoop;
                            c.loopPose = isLoop;
                            c.lockRootRotation = true;
                            c.keepOriginalOrientation = true;
                            c.lockRootPositionXZ = true;
                            c.keepOriginalPositionXZ = true;
                            c.lockRootHeightY = true;
                            bool keepOrigY = c.name.Contains("BroomRide") || c.name.Contains("CuteFall") || c.name.Contains("WallClimb");
                            c.keepOriginalPositionY = keepOrigY;
                            c.heightFromFeet = !keepOrigY;
                            defClips[i] = c;
                        }
                        imp.clipAnimations = defClips;
                        imp.SaveAndReimport();
                    }
                }

                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                {
                    if (obj is AnimationClip ac && !ac.name.StartsWith("__preview__"))
                    {
                        string clean = ac.name.Contains("|") ? ac.name.Substring(ac.name.LastIndexOf('|') + 1) : ac.name;
                        clips[clean] = ac;
                        Debug.Log($"[WitchAnimatorPatcher] Clip ready: '{clean}' ({ac.length:F2}s)");
                    }
                }
            }

            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (ctrl == null)
            {
                Debug.LogError($"[WitchAnimatorPatcher] AnimatorController not found at {ControllerPath}!");
                return;
            }

            // Preserve asset GUID! Clear existing states/params cleanly and rebuild state machine in-place.
            while (ctrl.parameters.Length > 0) ctrl.RemoveParameter(0);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("VerticalVel", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("OnBroom", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Sliding", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("WallClimbing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("WallClimbSpeed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("WallRunning", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Dash", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Gale", AnimatorControllerParameterType.Trigger);

            var layers = ctrl.layers;
            layers[0].iKPass = true;
            var sm = layers[0].stateMachine;
            foreach (var tr in sm.anyStateTransitions) sm.RemoveAnyStateTransition(tr);
            foreach (var cs in sm.states) sm.RemoveState(cs.state);

            // Clean orphaned sub-assets (like old BlendTrees) inside controller before adding fresh BlendTree
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(ControllerPath))
            {
                if (sub is BlendTree bt)
                    Object.DestroyImmediate(bt, true);
            }

            // 1. Locomotion BlendTree
            var locoState = sm.AddState("Locomotion", new Vector3(260, 40, 0));
            var tree = new BlendTree
            {
                name = "LocomotionTree",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, ctrl);
            if (clips.TryGetValue("Witch_RelaxedIdle_Loop", out var cIdle)) tree.AddChild(cIdle, 0.0f);
            else if (clips.TryGetValue("Idle_Loop", out var cIdleFb)) tree.AddChild(cIdleFb, 0.0f);
            if (clips.TryGetValue("Walk_Loop", out var cWalk)) tree.AddChild(cWalk, 3.0f);
            if (clips.TryGetValue("Jog_Fwd_Loop", out var cJog)) tree.AddChild(cJog, 6.6f);
            if (clips.TryGetValue("Sprint_Loop", out var cSprint)) tree.AddChild(cSprint, 10.8f);
            locoState.motion = tree;
            sm.defaultState = locoState;

            // 2. Airborne (Upgraded Dynamic Wuthering Waves Falling Motion!)
            var airState = sm.AddState("Airborne", new Vector3(560, 40, 0));
            if (clips.TryGetValue("Witch_CuteFall_Loop", out var cWuWaFall)) airState.motion = cWuWaFall;
            else if (clips.TryGetValue("Jump_Loop", out var cJump)) airState.motion = cJump;
            airState.speed = 1.15f;

            // 3. WallClimb (NEW! Dedicated Athletic Alternating Wall-Climbing State!)
            var wallClimbState = sm.AddState("WallClimb", new Vector3(560, -110, 0));
            if (clips.TryGetValue("Witch_WallClimb_Loop", out var cWallClimb)) wallClimbState.motion = cWallClimb;
            wallClimbState.speed = 1.0f;
            wallClimbState.speedParameterActive = true;
            wallClimbState.speedParameter = "WallClimbSpeed";

            // 4. WallRun (Spider-Man Sideways Wall-Run uses energetic Sprint_Loop @ 1.32x — NEVER Falling!)
            var wallRunState = sm.AddState("WallRun", new Vector3(560, -210, 0));
            if (clips.TryGetValue("Sprint_Loop", out var cWallSprint)) wallRunState.motion = cWallSprint;
            wallRunState.speed = 1.32f;

            // 5. BroomRide
            var broomState = sm.AddState("BroomRide", new Vector3(260, -140, 0));
            if (clips.TryGetValue("Witch_BroomRide_Loop", out var cBroom)) broomState.motion = cBroom;

            // 6. Slide
            var slideState = sm.AddState("Slide", new Vector3(260, 190, 0));
            if (clips.TryGetValue("Crouch_Fwd_Loop", out var cSlide)) slideState.motion = cSlide;

            // 7. Dash
            var dashState = sm.AddState("Dash", new Vector3(560, 190, 0));
            if (clips.TryGetValue("Witch_ArcaneDash_Lunge", out var cDash)) dashState.motion = cDash;
            dashState.speed = 1.85f;

            // 8. GaleCast
            var galeState = sm.AddState("GaleCast", new Vector3(260, -240, 0));
            if (clips.TryGetValue("Spell_Simple_Shoot", out var cSpell)) galeState.motion = cSpell;
            galeState.speed = 1.35f;

            // Transitions
            var toAir = locoState.AddTransition(airState);
            toAir.hasExitTime = false; toAir.duration = 0.09f;
            toAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            toAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");
            toAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "WallClimbing");
            toAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "WallRunning");

            var airToGround = airState.AddTransition(locoState);
            airToGround.hasExitTime = false; airToGround.duration = 0.08f;
            airToGround.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            airToGround.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");
            airToGround.AddCondition(AnimatorConditionMode.IfNot, 0f, "WallClimbing");

            // AnyState -> WallClimb (guaranteed priority over Airborne whenever WallClimbing == true!)
            var anyToWallClimb = sm.AddAnyStateTransition(wallClimbState);
            anyToWallClimb.hasExitTime = false; anyToWallClimb.duration = 0.10f; anyToWallClimb.canTransitionToSelf = false;
            anyToWallClimb.AddCondition(AnimatorConditionMode.If, 0f, "WallClimbing");
            anyToWallClimb.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");

            var climbToGround = wallClimbState.AddTransition(locoState);
            climbToGround.hasExitTime = false; climbToGround.duration = 0.10f;
            climbToGround.AddCondition(AnimatorConditionMode.IfNot, 0f, "WallClimbing");
            climbToGround.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

            var climbToAir = wallClimbState.AddTransition(airState);
            climbToAir.hasExitTime = false; climbToAir.duration = 0.10f;
            climbToAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "WallClimbing");
            climbToAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            climbToAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");

            // AnyState -> WallRun (sideways wall-running plays Sprint_Loop instead of Airborne!)
            var anyToWallRun = sm.AddAnyStateTransition(wallRunState);
            anyToWallRun.hasExitTime = false; anyToWallRun.duration = 0.10f; anyToWallRun.canTransitionToSelf = false;
            anyToWallRun.AddCondition(AnimatorConditionMode.If, 0f, "WallRunning");
            anyToWallRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "WallClimbing");
            anyToWallRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");

            var wrToGround = wallRunState.AddTransition(locoState);
            wrToGround.hasExitTime = false; wrToGround.duration = 0.10f;
            wrToGround.AddCondition(AnimatorConditionMode.IfNot, 0f, "WallRunning");
            wrToGround.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

            var wrToAir = wallRunState.AddTransition(airState);
            wrToAir.hasExitTime = false; wrToAir.duration = 0.10f;
            wrToAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "WallRunning");
            wrToAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            wrToAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");

            // BroomRide transitions
            var anyToBroom = sm.AddAnyStateTransition(broomState);
            anyToBroom.hasExitTime = false; anyToBroom.duration = 0.14f; anyToBroom.canTransitionToSelf = false;
            anyToBroom.AddCondition(AnimatorConditionMode.If, 0f, "OnBroom");

            var broomToLoco = broomState.AddTransition(locoState);
            broomToLoco.hasExitTime = false; broomToLoco.duration = 0.12f;
            broomToLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");
            broomToLoco.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

            var broomToAir = broomState.AddTransition(airState);
            broomToAir.hasExitTime = false; broomToAir.duration = 0.12f;
            broomToAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");
            broomToAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

            // Slide transitions
            var locoToSlide = locoState.AddTransition(slideState);
            locoToSlide.hasExitTime = false; locoToSlide.duration = 0.09f;
            locoToSlide.AddCondition(AnimatorConditionMode.If, 0f, "Sliding");

            var slideToLoco = slideState.AddTransition(locoState);
            slideToLoco.hasExitTime = false; slideToLoco.duration = 0.10f;
            slideToLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "Sliding");

            // Dash transitions
            var anyToDash = sm.AddAnyStateTransition(dashState);
            anyToDash.hasExitTime = false; anyToDash.duration = 0.05f; anyToDash.canTransitionToSelf = false;
            anyToDash.AddCondition(AnimatorConditionMode.If, 0f, "Dash");
            anyToDash.AddCondition(AnimatorConditionMode.IfNot, 0f, "OnBroom");
            anyToDash.AddCondition(AnimatorConditionMode.IfNot, 0f, "WallClimbing");

            var dashExit = dashState.AddTransition(locoState);
            dashExit.hasExitTime = true; dashExit.exitTime = 0.78f; dashExit.duration = 0.12f;

            // GaleCast transitions
            var anyToGale = sm.AddAnyStateTransition(galeState);
            anyToGale.hasExitTime = false; anyToGale.duration = 0.07f; anyToGale.canTransitionToSelf = false;
            anyToGale.AddCondition(AnimatorConditionMode.If, 0f, "Gale");

            var galeExit = galeState.AddTransition(airState);
            galeExit.hasExitTime = true; galeExit.exitTime = 0.68f; galeExit.duration = 0.14f;

            ctrl.layers = layers;
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[WitchAnimatorPatcher] Patched AC_WitchCourier_Humanoid.controller IN-PLACE with WuWa Fall + WallClimb + WallRun!");
        }
    }
}
