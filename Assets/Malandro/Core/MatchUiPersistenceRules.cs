namespace Malandro.Core
{
    /// <summary>
    /// Contrato: el layout que el diseñador mueve a mano debe persistir.
    /// Ningún código automático (abrir, compilar, Play) escribe RectTransforms de HUD.
    /// Los menús Ensure* no reposicionan nodos existentes; BuildAll no regenera Powerups/Piles si ya existen.
    /// </summary>
    public static class MatchUiPersistenceRules
    {
        public const string CanonicalPrefabPath = "Assets/Malandro/Prefabs/Combat/MatchCanvas.prefab";
        public const string CanonicalScenePath = "Assets/Scenes/MalandroMatch.unity";

        public static readonly string[] DesignerOwnedNodeNames =
        {
            "Powerup 0",
            "Powerup 1",
            "Pile Us",
            "Pile Them",
            "Carton Power Bar Us",
            "Carton Power Bar Them",
            "Seat Partner",
            "Seat Partner Back",
            "Seat RivalA",
            "Seat RivalA Back",
            "Seat RivalB",
            "Seat RivalB Back",
            "Score Us",
            "Score Them"
        };

        /// <summary>Si el nodo ya existe, Ensure/BuildAll no debe tocar su RectTransform.</summary>
        public static bool MustPreserveExistingNode(string nodeName, bool nodeAlreadyExists)
        {
            if (!nodeAlreadyExists || string.IsNullOrEmpty(nodeName)) return false;
            for (int i = 0; i < DesignerOwnedNodeNames.Length; i++)
            {
                if (DesignerOwnedNodeNames[i] == nodeName)
                    return true;
            }
            return false;
        }

        /// <summary>WireScene destructivo solo con confirmación explícita (BuildAll full regen).</summary>
        public static bool WireSceneMayDestroyCanvas(bool userConfirmedDestructiveRebuild)
        {
            return userConfirmedDestructiveRebuild;
        }

        /// <summary>Ensure Seat Chrome no debe llamar ResetLayout.</summary>
        public static bool EnsureSeatChromeMayCallResetLayout()
        {
            return false;
        }

        /// <summary>Reset layout no debe reinstanciar la escena.</summary>
        public static bool ResetLayoutMayReinstantiateScene()
        {
            return false;
        }

        /// <summary>BuildAll no regenera Powerups/Piles si el prefab ya los tiene.</summary>
        public static bool BuildAllMayRewriteExistingPowerupsOrPiles(bool nodeAlreadyExists)
        {
            return !nodeAlreadyExists;
        }
    }
}
