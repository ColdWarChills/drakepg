using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Drakepg
{
    public static partial class Fx
    {
        // Lossless RGBA32 from the existing vector shapes. No texture importer resizing, atlas
        // bleeding or sprite cuts. BlockArt still draws any missing or newly added key on demand.
        const string PiecePath = "Fx/BlockPieces";
        const int PieceVersion = 1;
        static bool piecesLoaded;

        internal static void LoadBlockPieces()
        {
            if (piecesLoaded) return;
            piecesLoaded = true;
            var file = Resources.Load<TextAsset>(PiecePath);
            if (file == null) return;
            using var memory = new MemoryStream(file.bytes);
            using var stream = new DeflateStream(memory, CompressionMode.Decompress);
            using var reader = new BinaryReader(stream);
            if (reader.ReadInt32() != PieceVersion) return;
            int count = reader.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                string key = reader.ReadString();
                int w = reader.ReadInt32(), h = reader.ReadInt32();
                float ppu = reader.ReadSingle();
                var pixels = reader.ReadBytes(w * h * 4);
                if (blockArt.TryGetValue(key, out var current) && current != null) continue;
                var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    name = "block_" + key, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
                };
                texture.LoadRawTextureData(pixels);
                texture.Apply(false, true);
                var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f), ppu, 0, SpriteMeshType.FullRect);
                sprite.name = texture.name;
                blockArt[key] = sprite;
            }
        }

#if UNITY_EDITOR
        // Run after changing a BlockArt shape or the piece list. Only publish the completed pack.
        [UnityEditor.MenuItem("Drakepg/Rebuild block effect textures")]
        public static void BakeBlockPieces()
        {
            const string path = "Assets/Resources/" + PiecePath + ".bytes";
            using var memory = new MemoryStream();
            using (var stream = new DeflateStream(memory, System.IO.Compression.CompressionLevel.Optimal, true))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(PieceVersion);
                writer.Write(BlockEffects.Pieces.Length);
                foreach (var key in BlockEffects.Pieces)
                {
                    var s = DrawBlockArt(key, true);
                    var texture = s.texture;
                    try
                    {
                        writer.Write(key);
                        writer.Write(texture.width);
                        writer.Write(texture.height);
                        writer.Write(s.pixelsPerUnit);
                        writer.Write(texture.GetRawTextureData());
                    }
                    finally
                    {
                        Object.DestroyImmediate(s);
                        Object.DestroyImmediate(texture);
                    }
                }
            }
            File.WriteAllBytes(path, memory.ToArray());
            UnityEditor.AssetDatabase.ImportAsset(path);
        }
#endif
    }
}
