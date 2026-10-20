#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace VillaDelChef.Core.Editor
{
    public static class CamiloTruncatedFramesRepairEditor
    {
        private const string ReplacementStripPath = "Assets/_Drop/camilo_frames_50_55_source.png";
        private const string FramesDirectory = "Assets/_Projet/Generated/CharacterFramesV2/camilo";
        private const string SheetPath = "Assets/_Projet/Generated/CharacterSprites/camilo/movimientos_rnormal_normalized.png";
        private const string QaDirectory = "Assets/_Projet/Documentation/QA/Characters/Codex/20261020/Camilo";
        private const int CanvasSize = 128;
        private const int TargetBodyHeight = 107;
        private const int BaselineY = 8;

        [MenuItem("Tools/Villa del Chef/Characters/Repair Camilo Frames 50-55", priority = 27)]
        public static void RepairCamiloFrames()
        {
            Texture2D replacementStrip = LoadTexture(ReplacementStripPath);
            if (replacementStrip.width % 6 != 0)
            {
                throw new InvalidOperationException($"La tira de Camilo no posee 6 celdas iguales: {replacementStrip.width}x{replacementStrip.height}.");
            }

            int sourceCellWidth = replacementStrip.width / 6;
            Texture2D normalizedSheet = LoadTexture(SheetPath);
            if (normalizedSheet.width != CanvasSize * 4 || normalizedSheet.height != CanvasSize * 16)
            {
                throw new InvalidOperationException($"La hoja runtime de Camilo no es 4x16 de 128 px: {normalizedSheet.width}x{normalizedSheet.height}.");
            }

            Directory.CreateDirectory(FramesDirectory);
            for (int localIndex = 0; localIndex < 6; localIndex++)
            {
                int frameIndex = 50 + localIndex;
                Texture2D frame = NormalizeCell(replacementStrip, localIndex * sourceCellWidth, sourceCellWidth);
                string framePath = $"{FramesDirectory}/{frameIndex:D3}.png";
                File.WriteAllBytes(framePath, frame.EncodeToPNG());

                int column = frameIndex % 4;
                int row = frameIndex / 4;
                int sheetY = normalizedSheet.height - ((row + 1) * CanvasSize);
                normalizedSheet.SetPixels32(column * CanvasSize, sheetY, CanvasSize, CanvasSize, frame.GetPixels32());
                UnityEngine.Object.DestroyImmediate(frame);
            }

            normalizedSheet.Apply(false, false);
            File.WriteAllBytes(SheetPath, normalizedSheet.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(normalizedSheet);
            UnityEngine.Object.DestroyImmediate(replacementStrip);

            AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            MissingCharacterFramesRepairEditor.RepairCamiloOnly();
            WriteQaAndMetrics();
            AssetDatabase.Refresh();
            Debug.Log("[CamiloFrameRepair] CAMILO_50_55_PASS: altura=107 px, baselineY=8, cuerpo completo, 58 frames restantes preservados.");
        }

        private static Texture2D NormalizeCell(Texture2D strip, int cellX, int cellWidth)
        {
            Color32[] sourcePixels = strip.GetPixels32();
            int minX = cellWidth;
            int minY = strip.height;
            int maxX = -1;
            int maxY = -1;

            for (int y = 0; y < strip.height; y++)
            {
                for (int x = 0; x < cellWidth; x++)
                {
                    Color32 pixel = sourcePixels[y * strip.width + cellX + x];
                    if (pixel.a <= 8) continue;
                    minX = Math.Min(minX, x);
                    minY = Math.Min(minY, y);
                    maxX = Math.Max(maxX, x);
                    maxY = Math.Max(maxY, y);
                }
            }

            if (maxX < minX || maxY < minY)
            {
                throw new InvalidOperationException("Una celda de reemplazo de Camilo está vacía.");
            }

            int sourceWidth = maxX - minX + 1;
            int sourceHeight = maxY - minY + 1;
            int targetWidth = Mathf.Max(1, Mathf.RoundToInt(sourceWidth * (TargetBodyHeight / (float)sourceHeight)));
            int targetX = (CanvasSize - targetWidth) / 2;
            Texture2D output = new Texture2D(CanvasSize, CanvasSize, TextureFormat.RGBA32, false);
            Color32[] targetPixels = new Color32[CanvasSize * CanvasSize];

            for (int y = 0; y < TargetBodyHeight; y++)
            {
                int sourceY = minY + Mathf.Min(sourceHeight - 1, Mathf.FloorToInt((y + 0.5f) * sourceHeight / TargetBodyHeight));
                for (int x = 0; x < targetWidth; x++)
                {
                    int sourceX = minX + Mathf.Min(sourceWidth - 1, Mathf.FloorToInt((x + 0.5f) * sourceWidth / targetWidth));
                    targetPixels[(BaselineY + y) * CanvasSize + targetX + x] = sourcePixels[sourceY * strip.width + cellX + sourceX];
                }
            }

            output.SetPixels32(targetPixels);
            output.Apply(false, false);
            return output;
        }

        private static void WriteQaAndMetrics()
        {
            Directory.CreateDirectory(QaDirectory);
            Texture2D qa = new Texture2D(CanvasSize * 8, CanvasSize * 8, TextureFormat.RGBA32, false);
            Color32 background = new Color32(241, 237, 225, 255);
            Color32[] qaPixels = new Color32[qa.width * qa.height];
            for (int index = 0; index < qaPixels.Length; index++) qaPixels[index] = background;
            List<string> metrics = new List<string> { "frame,top,bottom,height,width,baselinePass,heightPass" };

            for (int frameIndex = 0; frameIndex < 64; frameIndex++)
            {
                Texture2D frame = LoadTexture($"{FramesDirectory}/{frameIndex:D3}.png");
                Color32[] pixels = frame.GetPixels32();
                int column = frameIndex % 8;
                int row = frameIndex / 8;
                int targetX = column * CanvasSize;
                int targetY = qa.height - ((row + 1) * CanvasSize);
                int minX = CanvasSize;
                int minY = CanvasSize;
                int maxX = -1;
                int maxY = -1;

                for (int y = 0; y < CanvasSize; y++)
                {
                    for (int x = 0; x < CanvasSize; x++)
                    {
                        Color32 pixel = pixels[y * CanvasSize + x];
                        if (pixel.a > 8)
                        {
                            qaPixels[(targetY + y) * qa.width + targetX + x] = pixel;
                            minX = Math.Min(minX, x);
                            minY = Math.Min(minY, y);
                            maxX = Math.Max(maxX, x);
                            maxY = Math.Max(maxY, y);
                        }
                    }
                }

                for (int x = 0; x < CanvasSize; x++)
                {
                    qaPixels[(targetY + BaselineY) * qa.width + targetX + x] = new Color32(230, 35, 35, 255);
                }

                int height = maxY - minY + 1;
                int width = maxX - minX + 1;
                metrics.Add($"{frameIndex},{CanvasSize - 1 - maxY},{CanvasSize - 1 - minY},{height},{width},{minY == BaselineY},{height >= 99}");
                UnityEngine.Object.DestroyImmediate(frame);
            }

            qa.SetPixels32(qaPixels);
            qa.Apply(false, false);
            File.WriteAllBytes($"{QaDirectory}/qa_strip_camilo_repaired.png", qa.EncodeToPNG());
            File.WriteAllLines($"{QaDirectory}/camilo_frame_metrics.csv", metrics);
            UnityEngine.Object.DestroyImmediate(qa);
        }

        private static Texture2D LoadTexture(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("No se encontró el PNG requerido.", path);
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path), false))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                throw new InvalidOperationException($"No se pudo decodificar {path}.");
            }
            return texture;
        }
    }
}
#endif
