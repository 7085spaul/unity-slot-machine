using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One masked vertical reel. The strip is rebuilt for every spin so the
/// animation can land on a predetermined symbol without changing the result.
/// </summary>
public sealed class SlotReel
{
    private const int SpinLoops = 12;

    private readonly RectTransform viewport;
    private readonly RectTransform strip;
    private readonly SlotRandom random;
    private readonly SlotArt art;
    private readonly float cellHeight;
    private Image[] cellImages = Array.Empty<Image>();
    private int paylineCellIndex = 1;

    public SlotSymbol[] Visible { get; private set; }
    public SlotSymbol Current => Visible != null && Visible.Length == 3 ? Visible[1] : null;

    public SlotReel(RectTransform viewport, SlotRandom random, SlotArt art)
    {
        this.viewport = viewport;
        this.random = random;
        this.art = art;
        this.cellHeight = viewport.rect.height / 3f;

        var stripObject = new GameObject("Reel Strip", typeof(RectTransform));
        strip = (RectTransform)stripObject.transform;
        strip.SetParent(viewport, false);
        strip.anchorMin = new Vector2(0f, 1f);
        strip.anchorMax = new Vector2(0f, 1f);
        strip.pivot = new Vector2(0f, 1f);
        strip.anchoredPosition = Vector2.zero;

        Visible = new[]
        {
            random.PickWeightedSymbol(),
            random.PickWeightedSymbol(),
            random.PickWeightedSymbol(),
        };
        ShowResting();
    }

    public void ShowResting()
    {
        paylineCellIndex = 1;
        BuildStrip(Visible);
        strip.anchoredPosition = Vector2.zero;
    }

    public void SetPaylineHighlight(bool highlighted)
    {
        if (cellImages == null || paylineCellIndex < 0 || paylineCellIndex >= cellImages.Length)
        {
            return;
        }

        cellImages[paylineCellIndex].color = highlighted
            ? new Color(1.15f, 1.08f, 0.78f, 1f)
            : Color.white;
    }

    /// <summary>
    /// Spins until <paramref name="target"/> is centered on the payline.
    /// </summary>
    public async Task SpinToAsync(
        SlotSymbol target,
        float duration,
        Func<float, float> ease,
        SlotAudio audio)
    {
        int landingIndex = 1 + (SpinLoops * SlotSymbolCatalog.All.Count);
        var sequence = new SlotSymbol[landingIndex + 2];

        // Keep the three currently visible symbols first so the strip does not jump.
        sequence[0] = Visible[0];
        sequence[1] = Visible[1];
        sequence[2] = Visible[2];
        for (int i = 3; i < sequence.Length; i++)
        {
            sequence[i] = random.PickWeightedSymbol();
        }

        SlotSymbol above = random.PickWeightedSymbol();
        SlotSymbol below = random.PickWeightedSymbol();
        sequence[landingIndex - 1] = above;
        sequence[landingIndex] = target;
        sequence[landingIndex + 1] = below;

        BuildStrip(sequence);
        paylineCellIndex = landingIndex;
        strip.anchoredPosition = Vector2.zero;

        float distance = (landingIndex - 1) * cellHeight;
        float elapsed = 0f;
        int lastCell = 0;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float offset = distance * ease(t);
            strip.anchoredPosition = new Vector2(0f, offset);

            int crossedCell = Mathf.FloorToInt(offset / cellHeight + 0.001f);
            if (crossedCell != lastCell)
            {
                lastCell = crossedCell;
                audio.Tick();
            }

            // Subtle scale effect during fast spin
            bool moving = t > 0.1f && t < 0.85f;
            if (moving)
            {
                float scale = 1f + 0.05f * Mathf.Sin((t - 0.1f) / 0.75f * Mathf.PI * 2f);
                strip.localScale = new Vector3(scale, scale, 1f);
            }
            else
            {
                strip.localScale = Vector3.one;
            }

            await Task.Yield();
        }

        strip.anchoredPosition = new Vector2(0f, distance);
        Visible = new[] { above, target, below };
    }

    private void BuildStrip(IReadOnlyList<SlotSymbol> symbols)
    {
        for (int i = strip.childCount - 1; i >= 0; i--)
        {
            Transform child = strip.GetChild(i);
            child.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(child.gameObject);
        }

        cellImages = new Image[symbols.Count];
        strip.sizeDelta = new Vector2(viewport.rect.width, symbols.Count * cellHeight);

        for (int i = 0; i < symbols.Count; i++)
        {
            cellImages[i] = CreateCell(symbols[i], i);
        }
    }

    private Image CreateCell(SlotSymbol symbol, int index)
    {
        var cellObject = new GameObject($"Cell {index}", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)cellObject.transform;
        rect.SetParent(strip, false);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(0f, -index * cellHeight);
        rect.sizeDelta = new Vector2(viewport.rect.width, cellHeight);

        var image = cellObject.GetComponent<Image>();
        image.sprite = art.GetSprite(symbol.ArtFileName);
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }
}
