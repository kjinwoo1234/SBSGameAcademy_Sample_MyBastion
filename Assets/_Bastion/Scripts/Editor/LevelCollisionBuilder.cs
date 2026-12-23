using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Bastion.EditorTools
{
    /// <summary>
    /// Level이나 LevelFront를 칠할 때마다 Collision 타일맵을 다시 만든다.
    /// 세로로 이어진 기둥마다 맨 윗칸을 빼고 충돌 타일을 깐다.
    /// </summary>
    [InitializeOnLoad]
    public static class LevelCollisionBuilder
    {
        const string CollisionName = "Collision";
        const string TilePath = "Assets/_Bastion/Art/Tiles/Collision/collision_0_0.asset";
        static readonly string[] SourceNames = { "Level", "LevelFront" };

        static readonly HashSet<Tilemap> pending = new HashSet<Tilemap>();

        static LevelCollisionBuilder()
        {
            Tilemap.tilemapTileChanged += OnTileChanged;
        }

        static void OnTileChanged(Tilemap map, Tilemap.SyncTile[] tiles)
        {
            if (Application.isPlaying || map == null || System.Array.IndexOf(SourceNames, map.name) < 0)
                return;

            Transform collision = map.transform.parent != null ? map.transform.parent.Find(CollisionName) : null;
            if (collision == null || !collision.TryGetComponent(out Tilemap target))
                return;

            // 한 번 칠할 때 여러 번 불리므로 모아서 한 번만 다시 만든다.
            if (pending.Count == 0)
                EditorApplication.delayCall += RebuildPending;
            pending.Add(target);
        }

        static void RebuildPending()
        {
            foreach (Tilemap target in pending)
            {
                if (target != null)
                    Rebuild(target);
            }
            pending.Clear();
        }

        /// <summary>같은 Grid 아래의 Level, LevelFront를 읽어 충돌 타일맵을 새로 채운다.</summary>
        public static void Rebuild(Tilemap collision)
        {
            var tile = AssetDatabase.LoadAssetAtPath<TileBase>(TilePath);
            if (tile == null)
            {
                Debug.LogWarning($"충돌 타일이 없습니다: {TilePath}");
                return;
            }

            var filled = new HashSet<Vector3Int>();
            foreach (string sourceName in SourceNames)
            {
                Transform source = collision.transform.parent.Find(sourceName);
                if (source == null || !source.TryGetComponent(out Tilemap map))
                    continue;

                foreach (Vector3Int cell in map.cellBounds.allPositionsWithin)
                {
                    if (map.HasTile(cell))
                        filled.Add(cell);
                }
            }

            Undo.RegisterCompleteObjectUndo(collision, "Rebuild Level Collision");
            collision.ClearAllTiles();
            foreach (Vector3Int cell in filled)
            {
                // 바로 위가 비어 있으면 기둥의 맨 윗칸이다.
                if (filled.Contains(cell + Vector3Int.up))
                    collision.SetTile(cell, tile);
            }
            EditorSceneManager.MarkSceneDirty(collision.gameObject.scene);
        }
    }
}
