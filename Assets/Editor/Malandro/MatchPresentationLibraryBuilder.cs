using System.Collections.Generic;
using System.IO;
using Malandro.Presentation;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Malandro.Editor
{
    public static class MatchPresentationLibraryBuilder
    {
        private const string AssetPath = "Assets/Resources/Malandro/MatchPresentationLibrary.asset";

        [MenuItem("Malandro/Build Match Presentation Library")]
        public static MatchPresentationLibrary Build()
        {
            ConfigureSpritesUnder("Assets/Art");
            ConfigureAudioUnder("Assets/Audio/SFX");

            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            MatchPresentationLibrary library = AssetDatabase.LoadAssetAtPath<MatchPresentationLibrary>(AssetPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<MatchPresentationLibrary>();
                AssetDatabase.CreateAsset(library, AssetPath);
            }

            library.CursorPointer = LoadSprite("Assets/Art/UI/Cursor/pointer.png");
            library.CursorLeftClick = LoadSprite("Assets/Art/UI/Cursor/left_click.png");
            library.CursorLeftHold = LoadSprite("Assets/Art/UI/Cursor/left_hold.png");
            library.CursorRightClick = LoadSprite("Assets/Art/UI/Cursor/right_click.png");
            library.CursorMiddleClick = LoadSprite("Assets/Art/UI/Cursor/middle_click.png");

            library.FloorBackgrounds = LoadSpritesInFolder("Assets/Art/Backgrounds/Partida/Floor");
            library.TableOverlays = LoadSpritesInFolder("Assets/Art/Backgrounds/Partida/Table");

            library.ScorePlayerBg = LoadSprite("Assets/Art/UI/Hud/Score/puntaje_player.png");
            library.ScorePlayerSquare = LoadSprite("Assets/Art/UI/Hud/Score/puntaje_player_c.png");
            library.ScorePlayerLayer = LoadSprite("Assets/Art/UI/Hud/Score/puntaje_player_l.png");
            library.ScoreCpuBg = LoadSprite("Assets/Art/UI/Hud/Score/puntaje_cpu.png");
            library.ScoreCpuSquare = LoadSprite("Assets/Art/UI/Hud/Score/puntaje_cpu_c.png");
            library.ScoreCpuLayer = LoadSprite("Assets/Art/UI/Hud/Score/puntaje_cpu_l.png");

            library.CartonPlayer = LoadSprite("Assets/Art/UI/Hud/Carton/carton_player.png");
            library.CartonCpu = LoadSprite("Assets/Art/UI/Hud/Carton/carton_cpu.png");

            library.PowerupSlotBg = LoadSprite("Assets/Art/UI/Hud/Powerups/powerup_bg.png");
            library.PowerupSlotFrame = LoadSprite("Assets/Art/UI/Hud/Powerups/powerup_frame.png");
            library.PowerupSlotBgPressed = LoadSprite("Assets/Art/UI/Hud/Powerups/powerup_bg_pressed.png");
            library.PowerupSlotFrameHover = LoadSprite("Assets/Art/UI/Hud/Powerups/powerup_frame_hover.png");
            library.PowerupItemSample = LoadSprite("Assets/Art/UI/Hud/Items/item_trompo_oro.png");

            library.HoldPreviewFrames = LoadSpritesInFolder("Assets/Art/UI/Hud/HoldPreview/Frames");
            library.HoldPreviewFront = LoadSprite("Assets/Art/UI/Hud/HoldPreview/hold_front.png");
            library.HoldPreviewFrontUnavailable = LoadSprite("Assets/Art/UI/Hud/HoldPreview/hold_front_unavailable.png");
            library.HoldSelectedFrames = LoadSpritesInFolder("Assets/Art/UI/Hud/HoldSelected/Frames");

            ConfigureFont("Assets/Art/Fonts/Bangers-Custom.ttf");
            library.HudFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/Bangers-Custom.ttf");
            EnsureTmpFontAsset("Assets/Art/Fonts/Bangers-Custom.ttf", "Assets/Art/Fonts/BangersCustomSDF.asset");

            // Super caída usa Assets/Art/VFX/Banners/caida/. banner_* viejos quedan en disco sin cablear.
            library.BannerBg = null;
            library.BannerFrame = null;
            library.BannerPlayer = null;
            library.BannerPartner = null;
            library.BannerRivalA = null;
            library.BannerRivalB = null;
            library.BannerGeneric = null;
            if (library.SuperCaidaBanner == null)
                library.SuperCaidaBanner = new MatchBannerSet();
            library.SuperCaidaBanner.Background = LoadSprite("Assets/Art/VFX/Banners/caida/CAIDA_BG.png");
            library.SuperCaidaBanner.Frame = LoadSprite("Assets/Art/VFX/Banners/caida/CAIDA_FRAME.png");
            library.SuperCaidaBanner.Mask = AssetDatabase.LoadAssetAtPath<Malandro.Content.MaskDefinition>(
                "Assets/Malandro/Content/Masks/SuperCaidaBannerMask.asset");
            library.SuperCaidaBanner.DefaultTitle = Malandro.Core.MatchFxMath.TitleSuperCaida;
            if (library.CaidaBanner == null)
                library.CaidaBanner = new MatchBannerSet();

            library.FrameAlly = LoadSprite("Assets/Art/UI/Hud/SeatFrames/frame_ally.png");
            library.FrameRival = LoadSprite("Assets/Art/UI/Hud/SeatFrames/frame_rival.png");
            library.ArrowAlly = LoadSprite("Assets/Art/UI/Hud/SeatFrames/arrow_ally.png");
            library.ArrowRival = LoadSprite("Assets/Art/UI/Hud/SeatFrames/arrow_rival.png");
            library.LightAlly = LoadSprite("Assets/Art/UI/Hud/SeatFrames/light_ally.png");
            library.LightRival = LoadSprite("Assets/Art/UI/Hud/SeatFrames/light_rival.png");
            library.ThinkBubble = LoadSprite("Assets/Art/UI/Hud/SeatFrames/bubble_think.png");

            library.Player = LoadCharacter(
                "Assets/Art/Characters/Player", "Jugador",
                Malandro.Core.MatchFxMath.IdPlayerDefault, null,
                library.FrameAlly, library.ArrowAlly, library.LightAlly);
            library.Partner = LoadCharacter(
                "Assets/Art/Characters/Partner", "Compañero",
                Malandro.Core.MatchFxMath.IdPartnerDefault, null,
                library.FrameAlly, library.ArrowAlly, library.LightAlly);
            library.RivalA = LoadCharacter(
                "Assets/Art/Characters/RivalA", "Rival A",
                Malandro.Core.MatchFxMath.IdRivalTopDefault, null,
                library.FrameRival, library.ArrowRival, library.LightRival);
            library.RivalB = LoadCharacter(
                "Assets/Art/Characters/RivalB", "Rival B",
                Malandro.Core.MatchFxMath.IdRivalBottomDefault, null,
                library.FrameRival, library.ArrowRival, library.LightRival);

            library.VfxCaida = LoadSpritesInFolder("Assets/Art/VFX/Caida");
            library.VfxAtaqueMeteorito = LoadSpritesInFolder("Assets/Art/VFX/AtaqueMeteorito");
            library.VfxSuperCaida = LoadSpritesInFolder("Assets/Art/VFX/SuperCaida");
            library.VfxLimpia = LoadSpritesInFolder("Assets/Art/VFX/Limpia");
            library.VfxHitspark = LoadSpritesInFolder("Assets/Art/VFX/Hitspark");
            library.VfxDamageParticle1Hit = LoadSpritesInFolder(
                "Assets/Art/VFX/Damage_particle", "vfx_particle1_hit");
            library.VfxDamageParticle2Hit = LoadSpritesInFolder(
                "Assets/Art/VFX/Damage_particle", "vfx_particle2_hit");

            library.SfxCardPlay = LoadClip("Assets/Audio/SFX/card_play.wav");
            library.SfxCardHover = LoadClip("Assets/Audio/SFX/card_hover.wav");
            library.SfxCardHold = LoadClip("Assets/Audio/SFX/card_hold.wav");
            library.SfxCapture = LoadClip("Assets/Audio/SFX/card_captura.wav");
            library.SfxCaida = LoadClip("Assets/Audio/SFX/card_caida.wav");
            library.SfxLimpia = LoadClip("Assets/Audio/SFX/card_limpia.wav");
            library.SfxSuperCaida = LoadClip("Assets/Audio/SFX/card_supercaida_vfx.wav");
            library.SfxDamage = LoadClip("Assets/Audio/SFX/match_damage.wav");
            library.SfxBanner = LoadClip("Assets/Audio/SFX/banner_supercaida.wav");
            library.SfxDeal = LoadClip("Assets/Audio/SFX/card_reparto.wav");
            library.SfxClick = LoadClip("Assets/Audio/SFX/button_click.wav");

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = library;
            Debug.Log("MatchPresentationLibrary construida en " + AssetPath);
            return library;
        }

        private static CharacterArtSet LoadCharacter(
            string folder, string label, string characterId, Sprite knockdownBanner,
            Sprite panelBack, Sprite panelArrow, Sprite panelLight)
        {
            CharacterArtSet set = new CharacterArtSet();
            set.DisplayLabel = label;
            set.CharacterId = characterId;
            set.KnockdownBanner = knockdownBanner;
            set.PanelBack = panelBack;
            set.PanelArrow = panelArrow;
            set.PanelLight = panelLight;
            // Panel/PanelHold legacy retirados: asientos usan MasterArt/HoldArt + máscara.
            set.Panel = null;
            set.PanelHold = null;
            return set;
        }

        private static void ConfigureSpritesUnder(string folder)
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                bool cursor = path.Contains("/Cursor/");
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }
                FilterMode filter = cursor ? FilterMode.Point : FilterMode.Bilinear;
                if (importer.filterMode != filter)
                {
                    importer.filterMode = filter;
                    changed = true;
                }
                int maxSize = path.Contains("/VFX/") ? 1024 : (path.Contains("/Backgrounds/") ? 2048 : 1024);
                if (importer.maxTextureSize != maxSize)
                {
                    importer.maxTextureSize = maxSize;
                    changed = true;
                }
                if (changed) importer.SaveAndReimport();
            }
        }

        private static void ConfigureAudioUnder(string folder)
        {
            if (!Directory.Exists(folder)) return;
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        private static Sprite[] LoadSpritesInFolder(string folder, string filenamePrefix = null)
        {
            List<Sprite> list = new List<Sprite>();
            if (!Directory.Exists(folder)) return list.ToArray();
            string[] files = Directory.GetFiles(folder, "*.png");
            System.Array.Sort(files);
            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace("\\", "/");
                if (path.EndsWith(".meta")) continue;
                if (!string.IsNullOrEmpty(filenamePrefix)
                    && !Path.GetFileNameWithoutExtension(path).StartsWith(
                        filenamePrefix, System.StringComparison.OrdinalIgnoreCase))
                    continue;
                // Keep only Assets-relative
                int idx = path.IndexOf("Assets/");
                if (idx >= 0) path = path.Substring(idx);
                Sprite sprite = LoadSprite(path);
                if (sprite != null) list.Add(sprite);
            }
            return list.ToArray();
        }

        private static Sprite LoadSprite(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string projectPath = path.Replace("\\", "/");
            int idx = projectPath.IndexOf("Assets/");
            if (idx >= 0) projectPath = projectPath.Substring(idx);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(projectPath);
            if (sprite != null) return sprite;
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(projectPath);
            for (int i = 0; i < assets.Length; i++)
                if (assets[i] is Sprite) return (Sprite)assets[i];
            return null;
        }

        private static AudioClip LoadClip(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string projectPath = path.Replace("\\", "/");
            int idx = projectPath.IndexOf("Assets/");
            if (idx >= 0) projectPath = projectPath.Substring(idx);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(projectPath);
        }

        private static void ConfigureFont(string path)
        {
            TrueTypeFontImporter importer = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
            if (importer == null) return;
            bool changed = false;
            if (importer.fontTextureCase != FontTextureCase.Dynamic)
            {
                importer.fontTextureCase = FontTextureCase.Dynamic;
                changed = true;
            }
            if (importer.fontSize != 90)
            {
                importer.fontSize = 90;
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }

        private static void EnsureTmpFontAsset(string ttfPath, string assetPath)
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null) return;
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return;
            try
            {
                // Requiere TMP Settings (Window > TextMeshPro > Import TMP Essential Resources).
                TMP_FontAsset tmp = TMP_FontAsset.CreateFontAsset(font);
                if (tmp == null) return;
                AssetDatabase.CreateAsset(tmp, assetPath);
                AssetDatabase.SaveAssets();
                Debug.Log("TMP Font Asset creado: " + assetPath);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("No se pudo crear TMP Font Asset (¿faltan Essential Resources?): " + ex.Message
                    + " — HudFont TrueType queda disponible para UI.Text.");
            }
        }
    }
}
