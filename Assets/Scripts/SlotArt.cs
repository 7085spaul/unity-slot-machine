using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Loads PNG art from Resources and caches runtime-created sprites.
/// The project intentionally uses default texture imports so the same PNGs
/// can also be referenced by the browser prototype at the repository root.
/// </summary>
public sealed class SlotArt
{
    private const string ResourceRoot = "Art";
    private const float PixelsPerUnit = 100f;

    private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
    private readonly Dictionary<string, Texture2D> textureCache = new Dictionary<string, Texture2D>();

    public Sprite GetSprite(string fileName)
    {
        string key = "full:" + fileName;
        if (spriteCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        Texture2D texture = GetTexture(fileName);
        if (texture == null)
        {
            return null;
        }

        var sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            PixelsPerUnit);
        spriteCache[key] = sprite;
        return sprite;
    }

    /// <summary>
    /// Returns one frame from a vertical sprite sheet. Frame zero is the top frame.
    /// </summary>
    public Sprite GetVerticalFrame(string fileName, int frameIndex, int frameCount)
    {
        string key = $"frame:{fileName}:{frameIndex}:{frameCount}";
        if (spriteCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        Texture2D texture = GetTexture(fileName);
        if (texture == null || frameCount <= 0)
        {
            return null;
        }

        float frameHeight = texture.height / (float)frameCount;
        // PNG row zero is at the top, while Unity sprite rectangles use the bottom-left origin.
        float y = texture.height - ((frameIndex + 1) * frameHeight);
        var rect = new Rect(0f, y, texture.width, frameHeight);
        var sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), PixelsPerUnit);
        spriteCache[key] = sprite;
        return sprite;
    }

    /// <summary>
    /// Returns a sub-rectangle from a sprite sheet. The input rect uses
    /// top-left PNG coordinates, matching how the source art was sliced in CSS.
    /// </summary>
    public Sprite GetRegion(string fileName, Rect topLeftRect)
    {
        string key = $"region:{fileName}:{topLeftRect.x}:{topLeftRect.y}:{topLeftRect.width}:{topLeftRect.height}";
        if (spriteCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        Texture2D texture = GetTexture(fileName);
        if (texture == null)
        {
            return null;
        }

        var unityRect = new Rect(
            topLeftRect.x,
            texture.height - topLeftRect.y - topLeftRect.height,
            topLeftRect.width,
            topLeftRect.height);
        var sprite = Sprite.Create(texture, unityRect, new Vector2(0.5f, 0.5f), PixelsPerUnit);
        spriteCache[key] = sprite;
        return sprite;
    }

    private Texture2D GetTexture(string fileName)
    {
        if (textureCache.TryGetValue(fileName, out var cached))
        {
            return cached;
        }

        string resourcePath = ResourceRoot + "/" + Path.GetFileNameWithoutExtension(fileName);
        UnityEngine.Object asset = Resources.Load<UnityEngine.Object>(resourcePath);
        Texture2D texture = asset as Texture2D;

        if (texture == null && asset is Sprite sprite)
        {
            texture = sprite.texture;
        }

        if (texture == null)
        {
            Debug.LogError($"Slot art not found at Resources/{resourcePath}");
            return null;
        }

        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        textureCache[fileName] = texture;
        return texture;
    }
}
