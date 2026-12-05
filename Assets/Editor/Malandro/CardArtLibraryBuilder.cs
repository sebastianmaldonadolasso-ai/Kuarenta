using System;
using System.Collections.Generic;
using System.IO;
using Malandro.Core;
using Malandro.Presentation;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    public static class CardArtLibraryBuilder
    {
        private const string SourceFolder = "Assets/Arte/Barajas/Casa aurora";
        private const string AssetPath = "Assets/Resources/Malandro/CardArtLibrary.asset";

        public static CardArtLibrary Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            CardArtLibrary library = AssetDatabase.LoadAssetAtPath<CardArtLibrary>(AssetPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<CardArtLibrary>();
                AssetDatabase.CreateAsset(library, AssetPath);
            }

            library.Cards.Clear();
            string[] files = Directory.GetFiles(SourceFolder, "*.png", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = files[i].Replace("\\", "/");
                string fileName = Path.GetFileNameWithoutExtension(assetPath);
                if (fileName.Equals("card_back_casa", StringComparison.OrdinalIgnoreCase))
                {
                    library.CardBack = LoadSprite(assetPath);
                    continue;
                }

                string[] parts = fileName.Split('_');
                if (parts.Length != 3 || !parts[0].Equals("card", StringComparison.OrdinalIgnoreCase))
                    continue;

                Suit suit;
                if (!TryParseSuit(parts[1], out suit))
                    continue;
                int rank;
                if (!int.TryParse(parts[2], out rank))
                    continue;

                Sprite sprite = LoadSprite(assetPath);
                if (sprite != null)
                    library.Cards.Add(new CardArtEntry { Suit = suit, Rank = rank, Face = sprite });
            }

            library.Cards.Sort((a, b) =>
            {
                int suitCompare = a.Suit.CompareTo(b.Suit);
                return suitCompare != 0 ? suitCompare : a.Rank.CompareTo(b.Rank);
            });

            if (library.CardBack == null)
                throw new InvalidOperationException("No se encontró card_back_casa.png.");
            if (library.Cards.Count != 40)
                throw new InvalidOperationException("Se esperaban 40 cartas; se encontraron " + library.Cards.Count + ".");

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return library;
        }

        private static Sprite LoadSprite(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
                if (assets[i] is Sprite)
                    return (Sprite)assets[i];
            return null;
        }

        private static bool TryParseSuit(string value, out Suit suit)
        {
            switch (value.ToLowerInvariant())
            {
                case "spades": suit = Suit.S; return true;
                case "hearts": suit = Suit.H; return true;
                case "diamonds": suit = Suit.D; return true;
                case "clubs": suit = Suit.C; return true;
                default: suit = Suit.S; return false;
            }
        }
    }
}
