using Malandro.Content;
using Malandro.Core;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Malandro.Flow
{
    /// <summary>
    /// Foto de la partida que acaba de terminar. La pantalla Reward la lee al abrirse.
    /// </summary>
    public static class MatchRewardState
    {
        public static bool HasSnapshot;
        public static MatchResult Result;
        public static int PlayerLife;
        public static int[] Limpias = { 0, 0 };
        public static int[] Caidas = { 0, 0 };
        public static int[] SuperCaidas = { 0, 0 };
        public static int[] Carton = { 0, 0 };
        public static int[] SuperPoderes = { 0, 0 };
        public static TeamDefinition PlayerTeam;
        public static TeamDefinition RivalTeam;
        public static CharacterDefinition RivalCharacter;
        public static ItemDefinition ChosenItem;
        public static int ChosenSucres;
        public static string SpokenLine;

        private const string HasKey = "Malandro.MatchReward.Has";
        private const string ResultKey = "Malandro.MatchReward.Result";
        private const string LifeKey = "Malandro.MatchReward.Life";
        private const string StatsKey = "Malandro.MatchReward.Stats";
        private const string PlayerKey = "Malandro.MatchReward.Player";
        private const string RivalKey = "Malandro.MatchReward.Rival";
        private const string CharacterKey = "Malandro.MatchReward.Character";
        private const string ItemKey = "Malandro.MatchReward.Item";
        private const string SucresKey = "Malandro.MatchReward.Sucres";
        private const string LineKey = "Malandro.MatchReward.Line";

        public static void Capture(MatchState state, TeamDefinition player, TeamDefinition rival)
        {
            if (state == null) return;
            HasSnapshot = true;
            Result = state.Result;
            PlayerLife = state.GetHp(TeamId.Us);
            Copy(Limpias, state.Limpias);
            Copy(Caidas, state.Caidas);
            Copy(SuperCaidas, state.SuperCaidas);
            Copy(Carton, state.CartonCollected);
            Copy(SuperPoderes, state.SuperPoderes);
            PlayerTeam = player;
            RivalTeam = rival;
            RivalCharacter = PickRivalCharacter(rival);
            ChosenItem = null;
            ChosenSucres = 0;
            SpokenLine = PickLine(RivalCharacter, Result == MatchResult.Victory);
            bool won = Result == MatchResult.Victory;
            char grade = RewardGradeMath.Grade(PlayerLife, won);
            RunMapState.SettleFightSucres(won, grade);
            Persist();
        }

        public static void RememberChoice(ItemDefinition item, int sucres = 0)
        {
            ChosenItem = item;
            ChosenSucres = sucres;
            Persist();
        }

        public static void RestoreIfNeeded()
        {
#if UNITY_EDITOR
            if (HasSnapshot) return;
            if (!SessionState.GetBool(HasKey, false)) return;
            HasSnapshot = true;
            Result = (MatchResult)SessionState.GetInt(ResultKey, (int)MatchResult.None);
            PlayerLife = SessionState.GetInt(LifeKey, 0);
            Unpack(SessionState.GetString(StatsKey, string.Empty));
            PlayerTeam = LoadTeam(SessionState.GetString(PlayerKey, string.Empty));
            RivalTeam = LoadTeam(SessionState.GetString(RivalKey, string.Empty));
            RivalCharacter = LoadCharacter(SessionState.GetString(CharacterKey, string.Empty));
            ChosenItem = LoadItem(SessionState.GetString(ItemKey, string.Empty));
            ChosenSucres = SessionState.GetInt(SucresKey, 0);
            SpokenLine = SessionState.GetString(LineKey, string.Empty);
#endif
        }

        private static string PickLine(CharacterDefinition character, bool playerWon)
        {
            if (character == null) return string.Empty;
            // Reward speaker is the rival team. Player win means that team lost.
            string[] pool = playerWon ? character.DefeatMessages : character.VictoryMessages;
            if (pool == null || pool.Length == 0) return string.Empty;
            int filled = 0;
            for (int i = 0; i < pool.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(pool[i])) filled++;
            }
            if (filled == 0) return string.Empty;
            int pick = Random.Range(0, filled);
            for (int i = 0; i < pool.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(pool[i])) continue;
                if (pick == 0) return pool[i].Trim();
                pick--;
            }
            return string.Empty;
        }

        private static CharacterDefinition PickRivalCharacter(TeamDefinition rival)
        {
            if (rival == null) return null;
            bool a = rival.SeatA != null;
            bool b = rival.SeatB != null;
            if (a && b) return Random.Range(0, 2) == 0 ? rival.SeatA : rival.SeatB;
            if (a) return rival.SeatA;
            return rival.SeatB;
        }

        private static void Copy(int[] dest, int[] source)
        {
            if (dest == null || dest.Length < 2) return;
            dest[0] = source != null && source.Length > 0 ? source[0] : 0;
            dest[1] = source != null && source.Length > 1 ? source[1] : 0;
        }

        private static void Persist()
        {
#if UNITY_EDITOR
            SessionState.SetBool(HasKey, HasSnapshot);
            SessionState.SetInt(ResultKey, (int)Result);
            SessionState.SetInt(LifeKey, PlayerLife);
            SessionState.SetString(StatsKey, Pack());
            SessionState.SetString(PlayerKey, GuidOf(PlayerTeam));
            SessionState.SetString(RivalKey, GuidOf(RivalTeam));
            SessionState.SetString(CharacterKey, GuidOf(RivalCharacter));
            SessionState.SetString(ItemKey, GuidOf(ChosenItem));
            SessionState.SetInt(SucresKey, ChosenSucres);
            SessionState.SetString(LineKey, SpokenLine ?? string.Empty);
#endif
        }

        private static string Pack()
        {
            return string.Join(",",
                Limpias[0], Limpias[1],
                Caidas[0], Caidas[1],
                SuperCaidas[0], SuperCaidas[1],
                Carton[0], Carton[1],
                SuperPoderes[0], SuperPoderes[1]);
        }

        private static void Unpack(string packed)
        {
            int[] values = new int[10];
            if (!string.IsNullOrEmpty(packed))
            {
                string[] parts = packed.Split(',');
                for (int i = 0; i < values.Length && i < parts.Length; i++)
                    int.TryParse(parts[i], out values[i]);
            }
            Limpias[0] = values[0]; Limpias[1] = values[1];
            Caidas[0] = values[2]; Caidas[1] = values[3];
            SuperCaidas[0] = values[4]; SuperCaidas[1] = values[5];
            Carton[0] = values[6]; Carton[1] = values[7];
            SuperPoderes[0] = values[8]; SuperPoderes[1] = values[9];
        }

        private static string GuidOf(Object asset)
        {
#if UNITY_EDITOR
            if (asset == null) return string.Empty;
            string path = AssetDatabase.GetAssetPath(asset);
            return string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path);
#else
            return string.Empty;
#endif
        }

        private static TeamDefinition LoadTeam(string guid)
        {
            return Load<TeamDefinition>(guid);
        }

        private static CharacterDefinition LoadCharacter(string guid)
        {
            return Load<CharacterDefinition>(guid);
        }

        private static ItemDefinition LoadItem(string guid)
        {
            return Load<ItemDefinition>(guid);
        }

        private static T Load<T>(string guid) where T : Object
        {
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(guid)) return null;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) return null;
            return AssetDatabase.LoadAssetAtPath<T>(path);
#else
            return null;
#endif
        }
    }
}
