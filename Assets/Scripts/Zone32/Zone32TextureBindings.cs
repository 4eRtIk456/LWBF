using System.Collections.Generic;
using UnityEngine;

public sealed class Zone32TextureBindings
{
    private static readonly int MainTexture = Shader.PropertyToID("_MainTex");
    private readonly Dictionary<long, Material> _materials = new Dictionary<long, Material>();

    public Material MaterialFor(Sprite sprite, Material template)
    {
        if (sprite == null || sprite.texture == null || template == null)
            return template;
        Texture texture = sprite.texture;
        long key = ((long)template.GetInstanceID() << 32) ^ (uint)texture.GetInstanceID();
        if (_materials.TryGetValue(key, out Material existing) && existing != null)
            return existing;
        Material material = new Material(template);
        material.name = "Zone32 isolated - " + texture.name;
        material.enableInstancing = false;
        material.SetOverrideTag("DisableBatching", "True");
        if (material.HasProperty(MainTexture))
            material.SetTexture(MainTexture, texture);
        _materials[key] = material;
        return material;
    }

    public void Bind(SpriteRenderer renderer, Sprite sprite, Material template)
    {
        if (renderer == null || sprite == null)
            return;
        renderer.sprite = sprite;
        BindTexture(renderer, sprite, template);
    }

    public void BindTexture(Renderer renderer, Sprite sprite, Material template)
    {
        if (renderer == null || sprite == null || sprite.texture == null)
            return;
        renderer.sharedMaterial = MaterialFor(sprite, template);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(block);
        block.SetTexture(MainTexture, sprite.texture);
        renderer.SetPropertyBlock(block);
    }

    public void Release()
    {
        foreach (Material material in _materials.Values)
            if (material != null)
                Object.Destroy(material);
        _materials.Clear();
    }
}
