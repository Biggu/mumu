using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// 通った経路の画像を、周りの通ったマスとのつながりで選ぶ
    /// </summary>
    public static class BlockPathFace
    {
        /// <summary>面の数（_0 〜 _14）</summary>
        private const int FaceCount = 15;
        /// <summary>辺とかどの数（ビットの幅）</summary>
        private const int DirectionCount = 4;
        /// <summary>テーマの経路画像のフォルダ（Sprites/Path/f_{id:000000}）</summary>
        private const string PathFolder = "Sprites/Path/f_{0:000000}";

        /// <summary>北・東・南・西（マップの y-1 が奥＝画面の上）</summary>
        private static readonly Vector2Int[] directions =
        {
            new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0)
        };

        /// <summary>0° の面（スプライト番号・辺・かど）</summary>
        private static readonly BaseFace[] baseFaces =
        {
            new BaseFace(0, 0, 0),
            new BaseFace(1, 1, 0),
            new BaseFace(2, 3, 0),
            new BaseFace(3, 3, 1),
            new BaseFace(4, 5, 0),
            new BaseFace(5, 7, 0),
            new BaseFace(6, 7, 1),
            new BaseFace(7, 7, 2),
            new BaseFace(8, 7, 3),
            new BaseFace(9, 15, 0),
            new BaseFace(10, 15, 1),
            new BaseFace(11, 15, 3),
            new BaseFace(12, 15, 5),
            new BaseFace(13, 15, 7),
            new BaseFace(14, 15, 15),
        };

        /// <summary>テーマごとの面の画像（読み込んだら使い回す）</summary>
        private static readonly Dictionary<int, Sprite[]> faceCache = new Dictionary<int, Sprite[]>();
        /// <summary>辺とかどの組み合わせごとの面と回転（最初に一度だけ作る）</summary>
        private static Dictionary<int, FaceRule> rules = null;

        /// <summary>
        /// 通ったマスの画像を、周りの通ったマスに合わせて設定する
        /// </summary>
        /// <param name="_image"></param>
        /// <param name="_themeId"></param>
        /// <param name="_cell"></param>
        /// <param name="_isWalked"></param>
        public static void Apply(Image _image, int _themeId, Vector2Int _cell, Func<Vector2Int, bool> _isWalked)
        {
            GetFace(_themeId, _cell, _isWalked, out Sprite sprite, out int clockwise);
            _image.sprite = sprite;
            _image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -clockwise);
        }

        /// <summary>
        /// 周りに つながるマスがあるか
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_isWalked"></param>
        public static bool HasConnection(Vector2Int _cell, Func<Vector2Int, bool> _isWalked)
        {
            foreach (Vector2Int direction in directions)
            {
                if (_isWalked(_cell + direction))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 周りの通ったマスから面の画像と時計回りの回転を求める
        /// </summary>
        /// <param name="_themeId"></param>
        /// <param name="_cell"></param>
        /// <param name="_isWalked"></param>
        /// <param name="_sprite"></param>
        /// <param name="_clockwise"></param>
        public static void GetFace(int _themeId, Vector2Int _cell, Func<Vector2Int, bool> _isWalked, out Sprite _sprite, out int _clockwise)
        {
            int edgeMask = 0;
            for (int i = 0; i < DirectionCount; i++)
            {
                if (_isWalked(_cell + directions[i]))
                {
                    edgeMask |= 1 << i;
                }
            }

            int cornerMask = 0;
            for (int i = 0; i < DirectionCount; i++)
            {
                int next = (i + 1) % DirectionCount;
                bool hasEdges = (edgeMask & (1 << i)) != 0 && (edgeMask & (1 << next)) != 0;
                if (hasEdges && _isWalked(_cell + directions[i] + directions[next]))
                {
                    cornerMask |= 1 << i;
                }
            }

            if (rules == null)
            {
                rules = buildRules();
            }

            FaceRule rule = rules[packMasks(edgeMask, cornerMask)];
            _sprite = loadFaces(_themeId)[rule.SpriteIndex];
            _clockwise = rule.Clockwise;
        }

        /// <summary>
        /// テーマの面の画像を読み込む（一度読んだテーマは使い回す）
        /// </summary>
        /// <param name="_themeId"></param>
        private static Sprite[] loadFaces(int _themeId)
        {
            if (faceCache.TryGetValue(_themeId, out Sprite[] faces))
            {
                return faces;
            }

            string sheetName = $"f_{_themeId:000000}";
            Sprite[] all = ResourceManager.Instance.LoadAll<Sprite>(string.Format(PathFolder, _themeId));
            faces = new Sprite[FaceCount];
            for (int i = 0; i < FaceCount; i++)
            {
                faces[i] = findSprite(all, $"{sheetName}_{i}");
            }

            faceCache.Add(_themeId, faces);
            return faces;
        }

        /// <summary>
        /// 名前でスプライトを探す（無ければ null）
        /// </summary>
        /// <param name="_sprites"></param>
        /// <param name="_name"></param>
        private static Sprite findSprite(Sprite[] _sprites, string _name)
        {
            foreach (Sprite sprite in _sprites)
            {
                if (sprite.name == _name)
                {
                    return sprite;
                }
            }
            return null;
        }

        /// <summary>
        /// 辺とかどの全組み合わせ（47 通り）から面と回転を決める
        /// </summary>
        private static Dictionary<int, FaceRule> buildRules()
        {
            var result = new Dictionary<int, FaceRule>();
            for (int edges = 0; edges < 16; edges++)
            {
                for (int corners = 0; corners < 16; corners++)
                {
                    if (isValidMask(edges, corners))
                    {
                        result.Add(packMasks(edges, corners), findRule(edges, corners));
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// かどは両側の辺があるときだけ立つ組み合わせか
        /// </summary>
        /// <param name="_edges"></param>
        /// <param name="_corners"></param>
        private static bool isValidMask(int _edges, int _corners)
        {
            for (int i = 0; i < DirectionCount; i++)
            {
                int next = (i + 1) % DirectionCount;
                bool hasCorner = (_corners & (1 << i)) != 0;
                bool hasEdges = (_edges & (1 << i)) != 0 && (_edges & (1 << next)) != 0;
                if (hasCorner && !hasEdges)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 0° の面を回して一致する面と回転を探す
        /// </summary>
        /// <param name="_edges"></param>
        /// <param name="_corners"></param>
        private static FaceRule findRule(int _edges, int _corners)
        {
            foreach (BaseFace face in baseFaces)
            {
                for (int steps = 0; steps < DirectionCount; steps++)
                {
                    if (rotateBits(face.Edges, steps) == _edges && rotateBits(face.Corners, steps) == _corners)
                    {
                        return new FaceRule(face.SpriteIndex, steps * 90);
                    }
                }
            }
            throw new InvalidOperationException($"経路の面が見つかりません: edges {_edges}, corners {_corners}");
        }

        /// <summary>
        /// ビットを時計回りに回す
        /// </summary>
        /// <param name="_bits"></param>
        /// <param name="_steps"></param>
        private static int rotateBits(int _bits, int _steps)
        {
            int result = 0;
            for (int i = 0; i < DirectionCount; i++)
            {
                if ((_bits & (1 << i)) != 0)
                {
                    result |= 1 << ((i + _steps) % DirectionCount);
                }
            }
            return result;
        }

        /// <summary>
        /// 辺とかどを 1 つの数にまとめる
        /// </summary>
        /// <param name="_edges"></param>
        /// <param name="_corners"></param>
        private static int packMasks(int _edges, int _corners)
        {
            return _edges | (_corners << DirectionCount);
        }

        /// <summary>
        /// 0° の面（スプライト番号・辺・かど）
        /// </summary>
        private readonly struct BaseFace
        {
            public readonly int SpriteIndex;
            public readonly int Edges;
            public readonly int Corners;

            /// <summary>
            /// 基本の面の情報を作る
            /// </summary>
            /// <param name="_spriteIndex"></param>
            /// <param name="_edges"></param>
            /// <param name="_corners"></param>
            public BaseFace(int _spriteIndex, int _edges, int _corners)
            {
                SpriteIndex = _spriteIndex;
                Edges = _edges;
                Corners = _corners;
            }
        }

        /// <summary>
        /// 面の番号と時計回りの回転（度）
        /// </summary>
        private readonly struct FaceRule
        {
            public readonly int SpriteIndex;
            public readonly int Clockwise;

            /// <summary>
            /// 面の向きの決まりを作る
            /// </summary>
            /// <param name="_spriteIndex"></param>
            /// <param name="_clockwise"></param>
            public FaceRule(int _spriteIndex, int _clockwise)
            {
                SpriteIndex = _spriteIndex;
                Clockwise = _clockwise;
            }
        }
    }
}
