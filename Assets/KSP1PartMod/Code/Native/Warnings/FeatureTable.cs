using System;
using System.Collections.Generic;
using System.Linq;

namespace KSP1PartMod.Native.Warnings
{
    /// <summary>What a KSP1 module becomes in KSP2 (missing-feature warnings, 0.21.0). Pure.
    /// <list type="bullet">
    /// <item><b>Redux</b>: imported by Redux itself;</item>
    /// <item><b>Ours</b>: reproduced by this mod while its switch is on, missing when it is off;</item>
    /// <item><b>Partial</b>: reproduced as a picture or in part: said to the player;</item>
    /// <item><b>Missing</b>: a function of the part that does not exist;</item>
    /// <item><b>Ignored</b>: cosmetic, inventory, mod plumbing: nothing a player would miss.</item>
    /// </list>A module that is not listed is unknown: never shown to the player, counted for the log.</summary>
    public enum Support { Redux, Ours, Partial, Missing, Ignored, Unknown }

    public static class FeatureTable
    {
        /// <summary>The feature switches an <see cref="Support.Ours"/> or partial entry depends on.</summary>
        public static class Switches
        {
            public const string Animations = "animations";
            public const string Plugins = "plugins";
            public const string Science = "science";
            public const string Crossfeed = "crossfeed";
            public const string Heatshields = "heatshields";
            public const string Converters = "converters";
            public const string Drills = "drills";
            public const string SurveyScanners = "survey_scanners";
            public const string ResourceScanners = "resource_scanners";
            public const string Radiators = "radiators";
            public const string Wheels = "wheels";
            public const string ProceduralFairings = "procedural_fairings";
            public const string SafFairings = "saf_fairings";
            public const string Clamps = "launch_clamps";
            public const string Structural = "structural_nodes";
            public const string Servos = "servos";
            public const string BdbDecouplers = "bdb_decouplers";
        }

        public struct Entry
        {
            public Support Support;
            /// <summary>The French line shown when missing or partial.</summary>
            public string Label;
            /// <summary>The switch the entry depends on, or null.</summary>
            public string Switch;
        }

        private static readonly Dictionary<string, Entry> Table = Build();

        public static Entry Of(string module)
        {
            if (!string.IsNullOrWhiteSpace(module) && Table.TryGetValue(module.Trim(), out var e)) return e;
            return new Entry { Support = Support.Unknown };
        }

        public static IEnumerable<string> Known => Table.Keys;

        private static Dictionary<string, Entry> Build()
        {
            var t = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            void Add(Support s, string label, string sw, params string[] names)
            {
                foreach (var n in names) t.Add(n, new Entry { Support = s, Label = label, Switch = sw });
            }

            Add(Support.Redux, null, null, "ModuleB9PartSwitch", "ModuleDataTransmitter", "ModuleEnginesFX", "ModuleEngines", "MultiModeEngine",
                "ModuleDecouple", "ModuleAnchoredDecoupler", "ModuleRCS", "ModuleRCSFX", "ModuleGimbal", "ModuleAnimateGeneric", "ModuleCommand",
                "ModuleReactionWheel", "ModuleSAS", "ModulePartVariants", "ModuleCargoBay", "ModuleDeployableSolarPanel", "FXModuleLookAtConstraint",
                "ModuleAlternator", "ModuleB9DisableTransform", "ModuleLiftingSurface", "ModuleControlSurface", "ModuleAeroSurface",
                "ModuleDockingNode", "ModuleWheelDeployment", "ModuleGenerator", "ModuleProbeControlPoint", "ModuleParachute", "ModuleLight",
                "ModuleResourceIntake", "ModuleLandingLeg", "ModuleAnimatedDecoupler", "ModuleTundraDecoupler", "ModuleAnimatedAnchoredDecoupler");

            // Jettison shrouds are Redux's, and ours when theirs would break: working either way.
            Add(Support.Redux, null, null, "ModuleJettison", "ModuleDeployableAero");

            Add(Support.Ours, "Éléments animés", Switches.Animations, "ModuleColorChanger", "FXModuleThrottleEffects", "FXModuleAnimateThrottle",
                "ModuleAnimateHeat", "ModuleAnimationGroup", "ModuleDeployablePart", "ModuleDeployableAntenna");
            Add(Support.Ours, "Animations de moteur et de mécanisme", Switches.Plugins, "ModuleDeployableEngine", "ModuleBdbAnimatedEngine",
                "ModuleMultiStateEngine", "ModuleAdvancedLookAtConstraint", "ModuleBdbDecouplerAnimation", "FXModuleAnimateRCS",
                "ModuleBdbRCSEmissive", "ModuleBDBDeployableMeshHider", "ModuleBdbAccelAnimation", "ModuleBdbAnimationMass",
                "ModuleBdbMercuryLandingBag", "ModuleSEPEngineSwitch", "ModuleSEPProceduralEngineGUI", "FXModuleConstrainPosition");
            Add(Support.Ours, "Expériences scientifiques", Switches.Science, "ModuleScienceExperiment", "DMModuleScienceAnimate",
                "DMModuleScienceAnimateGeneric", "ModuleScienceContainer");
            Add(Support.Ours, "Interrupteur d'alimentation croisée", Switches.Crossfeed, "ModuleToggleCrossfeed");
            Add(Support.Ours, "Bouclier thermique", Switches.Heatshields, "ModuleAblator");
            Add(Support.Ours, "Convertisseur de ressources", Switches.Converters, "ModuleResourceConverter");
            Add(Support.Ours, "Foreuse", Switches.Drills, "ModuleResourceHarvester");
            Add(Support.Ours, "Scanner orbital", Switches.SurveyScanners, "ModuleOrbitalSurveyor");
            Add(Support.Ours, "Scanner de ressources", Switches.ResourceScanners, "ModuleResourceScanner");
            Add(Support.Ours, "Radiateur", Switches.Radiators, "ModuleActiveRadiator", "ModuleDeployableRadiator");
            Add(Support.Ours, "Roues et trains", Switches.Wheels, "ModuleWheelBase", "ModuleWheelSuspension", "ModuleWheelSteering",
                "ModuleWheelMotor", "ModuleWheelMotorSteering", "ModuleWheelBrakes", "ModuleWheelDamage", "ModuleWheelLock", "ModuleWheelBogey");
            Add(Support.Ours, "Coiffe", Switches.ProceduralFairings, "ModuleProceduralFairing");
            Add(Support.Ours, "Coiffe ajustable", Switches.SafFairings, "ModuleSimpleAdjustableFairing");
            Add(Support.Ours, "Pince de lancement", Switches.Clamps, "LaunchClamp");
            Add(Support.Ours, "Éléments d'interétage", Switches.Structural, "ModuleStructuralNode", "ModuleStructuralNodeToggle");

            Add(Support.Partial, "Robotique : visuelle seulement, les pièces attachées ne bougent pas", Switches.Servos,
                "ModuleRoboticServoHinge", "ModuleRoboticRotationServo", "ModuleRoboticServoPiston", "ModuleRoboticServoRotor");

            Add(Support.Missing, "Contrôleur robotique KAL", null, "ModuleRoboticController");
            Add(Support.Missing, "Laboratoire de recherche", null, "ModuleScienceLab", "ModuleScienceConverter");
            Add(Support.Missing, "Capteur d'environnement", null, "ModuleEnviroSensor");
            Add(Support.Missing, "Science de surface (EVA)", null, "ModuleGroundExperiment", "ModuleGroundSciencePart", "ModuleGroundCommsPart",
                "ModuleGroundExpControl", "ModuleGroundPart");
            Add(Support.Missing, "Siège ou équipement de sortie EVA", null, "KerbalSeat", "KerbalEVA", "ModuleEvaChute");
            Add(Support.Missing, "Grappin d'astéroïde", null, "ModuleGrappleNode");
            Add(Support.Missing, "Fonctions liées aux astéroïdes et comètes", null, "ModuleAsteroidDrill", "ModuleCometDrill", "ModuleAsteroid",
                "ModuleAsteroidInfo", "ModuleAsteroidResource", "ModuleComet", "ModuleCometInfo", "ModuleCometResource", "ModuleAsteroidAnalysis",
                "ModuleCometAnalysis", "ModuleAnalysisResource");
            Add(Support.Missing, "Scanner de biome ou scanner orbital", null, "ModuleBiomeScanner", "ModuleOrbitalScanner", "SentinelModule");
            Add(Support.Missing, "Vidange de ressources", null, "ModuleFuelJettison", "ModuleResourceDrain");
            Add(Support.Missing, "Conduite de carburant", null, "CModuleFuelLine");
            Add(Support.Missing, "Jambe de force", null, "CModuleStrut");
            Add(Support.Missing, "Chaleur des réacteurs", null, "ModuleCoreHeat");
            Add(Support.Ours, "Découpleur", Switches.BdbDecouplers, "ModuleAnchoredDecouplerBdb");
            Add(Support.Partial, "Découplage après combustion : à la main ou par l'étagement", Switches.BdbDecouplers, "ModuleBdbDecoupleAfterBurn",
                "ModuleBdbAnchoredDecoupleAfterBurn");
            Add(Support.Missing, "Largage de caches et de panneaux", null, "ModuleBdbJettison");
            Add(Support.Missing, "Largage automatique de la jupe (le découpleur reste manuel)", null, "ModuleBdbAtlasBoosterSkirt");
            Add(Support.Missing, "Allumage ou séquence automatique", null, "ModuleBdbSequentialFire", "ModuleBdbLesController", "ModuleBdbMercuryLES",
                "ModuleBdbCutDrogue");
            Add(Support.Missing, "Bras robotique", null, "ModuleRobotArmScanner");
            Add(Support.Missing, "Capot du module de service", null, "ModuleServiceModule");
            Add(Support.Missing, "Échelle rétractable", null, "RetractableLadder");
            Add(Support.Missing, "Gouvernes Starship", null, "ModuleSEPControlSurface");
            Add(Support.Missing, "Fonctions propres au moteur Raptor", null, "ModuleSEPRaptor");
            Add(Support.Missing, "Jambes réglables", null, "ModuleAdjustableLeg");
            Add(Support.Missing, "Mise à niveau de la base", null, "ModuleLevelingBase");
            Add(Support.Missing, "Feu d'artifice", null, "ModulePartFirework");
            Add(Support.Missing, "Portance de la pièce", null, "ModuleBdbPebkacLiftingSurface");

            Add(Support.Ignored, null, null, "ModuleCargoPart", "ModuleInventoryPart", "ModuleTestSubject", "ModuleSurfaceFX",
                "ModuleB9AssignUiGroups", "ModuleKerbNetAccess", "FlagDecal", "FlagDecalBackground", "ModuleDragModifier", "ModuleBdbDepthMask",
                "ModuleResourceAutoShiftState", "ModuleMirrorPlacement", "ModuleConductionMultiplier", "ModuleDynamicNodes",
                "ModuleBdbSymmetricalPart", "ModuleBdbDefAGHelper", "ModuleBdbSLAHelper", "ModuleSEPPartSwitchAction", "ModuleExperienceManagement",
                "ModuleOverheatDisplay", "ModuleStatusLight", "ModuleTripLogger", "CModuleLinkedMesh", "ModuleConformalDecal", "ModuleKISItem",
                "kOSProcessor", "ModulePhysicMaterial", "ModuleBdbStorablePart", "ModuleBdbScuppers", "ModuleBdbWetLab", "ModuleBdbCoronaHS",
                "ModuleGPS", "FlagSite", "FStextureSwitch2");
            return t;
        }
    }
}
