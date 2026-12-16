using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Malandro.Presentation
{
    /// <summary>
    /// Plays the one-shot meteor card sequence inside the table grid bounds.
    /// </summary>
    public sealed class MeteoriteRainEffect
    {
        private const float FramesPerSecond = 15f;
        private const float SpawnIntervalSeconds = 0.30f;
        private const float SpriteHeightFactor = 2.04f;
        private const float SpriteScaleMultiplier = 3.5f;
        private const float SizeReferenceAreaHeight = 220f;
        private const float LeftSpawnOffset = 0.40f;
        private const float BottomSpawnOffset = 0.20f;
        private const float TopSpawnInset = 0.45f;
        private const float MinSpawnStepFraction = 0.12f;
        private const float MaxSpawnStepFraction = 0.35f;
        private const float ReferenceWidth = 960f;
        private const float ReferenceHeight = 540f;
        private const float AreaLeft = 251f;
        private const float AreaRight = 748f;
        // Coordenadas verticales en espacio de Unity: Y=0 abajo y los valores mayores arriba.
        private const float AreaBottom = 300f;
        private const float AreaTop = 520f;

        private sealed class FallingMeteor
        {
            public Image Image;
            public float Elapsed;
            public float X;
            public float Y;
        }

        private readonly RectTransform canvasRoot;
        private readonly Sprite[] frames;
        private readonly float referenceCardSize;
        private readonly System.Random random = new System.Random();
        private readonly List<FallingMeteor> active = new List<FallingMeteor>(8);
        private readonly Stack<Image> pool = new Stack<Image>(8);

        private RectTransform layerRoot;
        private RectTransform clipRoot;
        private bool running;
        private bool fromRightToLeft;
        private int totalCount;
        private int spawnedCount;
        private float spawnTimer;
        private float boardWidth;
        private float boardHeight;
        private float meteorWidth;
        private float meteorHeight;
        private float minX;
        private float maxX;
        private float minY;
        private float maxY;
        private float lastSpawnX;
        private Action onComplete;

        public MeteoriteRainEffect(
            RectTransform canvasRoot,
            Sprite[] frames,
            float referenceCardSize)
        {
            this.canvasRoot = canvasRoot;
            this.referenceCardSize = Mathf.Max(1f, referenceCardSize);

            List<Sprite> validFrames = new List<Sprite>();
            if (frames != null)
            {
                for (int i = 0; i < frames.Length; i++)
                    if (frames[i] != null) validFrames.Add(frames[i]);
            }
            validFrames.Sort((a, b) =>
                string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            this.frames = validFrames.ToArray();

            if (this.canvasRoot == null || this.frames.Length == 0)
                return;

            GameObject layerObject = new GameObject("Meteorite Rain Layer", typeof(RectTransform));
            layerRoot = layerObject.GetComponent<RectTransform>();
            layerRoot.SetParent(this.canvasRoot, false);
            layerRoot.anchorMin = Vector2.zero;
            layerRoot.anchorMax = Vector2.one;
            layerRoot.pivot = new Vector2(0.5f, 0.5f);
            layerRoot.anchoredPosition = Vector2.zero;
            layerRoot.offsetMin = Vector2.zero;
            layerRoot.offsetMax = Vector2.zero;
            layerRoot.localScale = Vector3.one;
            layerRoot.SetAsLastSibling();

            GameObject clipObject = new GameObject(
                "Meteorite Board Clip", typeof(RectTransform), typeof(RectMask2D));
            clipRoot = clipObject.GetComponent<RectTransform>();
            clipRoot.SetParent(layerRoot, false);
            clipRoot.anchorMin = new Vector2(0.5f, 0.5f);
            clipRoot.anchorMax = new Vector2(0.5f, 0.5f);
            clipRoot.pivot = new Vector2(0.5f, 0.5f);
            clipRoot.anchoredPosition = Vector2.zero;
            clipRoot.sizeDelta = Vector2.zero;
            clipRoot.localScale = Vector3.one;
            layerRoot.gameObject.SetActive(false);
        }

        public bool Play(int meteorCount, bool fromRightToLeft, Action completed)
        {
            if (running) Cancel();
            if (meteorCount <= 0 || frames.Length == 0 || layerRoot == null || clipRoot == null)
                return false;
            if (!UpdateBoardBounds())
                return false;

            totalCount = meteorCount;
            spawnedCount = 0;
            spawnTimer = 0f;
            this.fromRightToLeft = fromRightToLeft;
            onComplete = completed;
            running = true;
            layerRoot.gameObject.SetActive(true);
            SpawnMeteor();
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (!running || deltaTime <= 0f) return;

            if (spawnedCount < totalCount)
            {
                spawnTimer += deltaTime;
                while (spawnedCount < totalCount && spawnTimer >= SpawnIntervalSeconds)
                {
                    spawnTimer -= SpawnIntervalSeconds;
                    SpawnMeteor();
                }
            }

            float duration = frames.Length / FramesPerSecond;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                FallingMeteor meteor = active[i];
                meteor.Elapsed += deltaTime;

                int frameIndex = Mathf.Min(
                    frames.Length - 1, Mathf.FloorToInt(meteor.Elapsed * FramesPerSecond));
                meteor.Image.sprite = frames[frameIndex];

                if (meteor.Elapsed < duration) continue;
                meteor.Image.gameObject.SetActive(false);
                pool.Push(meteor.Image);
                active.RemoveAt(i);
            }

            if (spawnedCount < totalCount || active.Count > 0) return;
            running = false;
            layerRoot.gameObject.SetActive(false);
            Action callback = onComplete;
            onComplete = null;
            if (callback != null) callback();
        }

        public void Cancel()
        {
            running = false;
            onComplete = null;
            spawnTimer = 0f;
            for (int i = 0; i < active.Count; i++)
            {
                Image image = active[i].Image;
                if (image == null) continue;
                image.gameObject.SetActive(false);
                pool.Push(image);
            }
            active.Clear();
            if (layerRoot != null) layerRoot.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            Cancel();
            if (layerRoot == null) return;
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(layerRoot.gameObject);
            else
                UnityEngine.Object.DestroyImmediate(layerRoot.gameObject);
            layerRoot = null;
            clipRoot = null;
            pool.Clear();
        }

        private bool UpdateBoardBounds()
        {
            if (canvasRoot == null || clipRoot == null)
                return false;

            Rect canvas = canvasRoot.rect;
            float scaleX = canvas.width / ReferenceWidth;
            float scaleY = canvas.height / ReferenceHeight;
            float left = canvas.xMin + AreaLeft * scaleX;
            float right = canvas.xMin + AreaRight * scaleX;
            float top = canvas.yMin + AreaTop * scaleY;
            float bottom = canvas.yMin + AreaBottom * scaleY;

            boardWidth = right - left;
            boardHeight = top - bottom;
            if (boardWidth <= 0f || boardHeight <= 0f) return false;

            clipRoot.anchoredPosition = new Vector2((left + right) * 0.5f, (bottom + top) * 0.5f);

            float aspect = frames[0].rect.height > 0f
                ? frames[0].rect.width / frames[0].rect.height
                : 1f;
            float currentDisplayedHeight = Mathf.Min(
                referenceCardSize * SpriteHeightFactor,
                SizeReferenceAreaHeight * scaleY * 0.7f);
            meteorHeight = currentDisplayedHeight * SpriteScaleMultiplier;
            meteorWidth = meteorHeight * aspect;
            float halfWidth = meteorWidth * 0.5f;
            float horizontalInset = Mathf.Min(halfWidth, boardWidth * 0.5f);
            minX = -boardWidth * 0.5f + horizontalInset;
            maxX = boardWidth * 0.5f - horizontalInset;

            // Se amplía la máscara para incluir los límites inferior e izquierdo.
            minY = -boardHeight * 0.5f;
            maxY = boardHeight * 0.5f;
            clipRoot.sizeDelta = new Vector2(
                Mathf.Max(boardWidth, meteorWidth) + boardWidth * LeftSpawnOffset * 2f,
                boardHeight + meteorHeight + boardHeight * BottomSpawnOffset * 2f);
            return boardWidth > 0f && boardHeight > 0f && maxX >= minX;
        }

        private void SpawnMeteor()
        {
            float leftmostX = minX - boardWidth * LeftSpawnOffset;
            float rightmostX = maxX;
            float lowestY = minY - boardHeight * BottomSpawnOffset;
            float highestY = maxY - boardHeight * TopSpawnInset;

            float usableWidth = rightmostX - leftmostX;
            float sweepStartX = fromRightToLeft ? rightmostX : leftmostX;
            float x = sweepStartX;
            if (spawnedCount > 0)
            {
                float minStep = usableWidth * MinSpawnStepFraction;
                float maxStep = usableWidth * MaxSpawnStepFraction;
                float step = RandomBetween(minStep, maxStep);
                float candidateX = lastSpawnX + (fromRightToLeft ? -step : step);
                bool reachedEdge = fromRightToLeft
                    ? candidateX < leftmostX
                    : candidateX > rightmostX;
                x = reachedEdge ? sweepStartX : candidateX;
            }
            lastSpawnX = x;

            FallingMeteor meteor = new FallingMeteor
            {
                Image = AcquireImage(),
                Elapsed = 0f,
                X = x,
                Y = RandomBetween(lowestY, highestY)
            };
            RectTransform rect = meteor.Image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(meteorWidth, meteorHeight);
            rect.anchoredPosition = new Vector2(meteor.X, meteor.Y);
            rect.localScale = new Vector3(fromRightToLeft ? -1f : 1f, 1f, 1f);
            meteor.Image.sprite = frames[0];
            meteor.Image.gameObject.SetActive(true);
            active.Add(meteor);
            spawnedCount++;
        }

        private float RandomBetween(float min, float max)
        {
            if (max <= min) return min;
            return min + (float)random.NextDouble() * (max - min);
        }

        private Image AcquireImage()
        {
            if (pool.Count > 0) return pool.Pop();

            GameObject imageObject = new GameObject(
                "Meteorite", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(clipRoot, false);
            Image image = imageObject.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = Color.white;
            return image;
        }

    }
}
