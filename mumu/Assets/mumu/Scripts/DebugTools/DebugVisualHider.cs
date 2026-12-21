#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// 見た目を隠すデバッグ（エディタだけ）。H で絵・文字・パーティクル・Spine を透明にし、もう一度 H で元に戻す
    /// </summary>
    public class DebugVisualHider : MonoBehaviour
    {
        /// <summary>隠す・戻すキー</summary>
        private const KeyCode ToggleKey = KeyCode.H;
        /// <summary>隠している間、新しく出た見た目を探す間隔（秒）</summary>
        private const float RescanInterval = 0.25f;

        /// <summary>隠している見た目（元の透明度と、透明度を変える処理）</summary>
        private struct CachedVisual
        {
            public UnityEngine.Object Target;
            public float Alpha;
            public Action<float> SetAlpha;
        }

        private readonly List<CachedVisual> visuals = new List<CachedVisual>();
        /// <summary>覚えた対象（同じものを二度覚えないため）</summary>
        private readonly HashSet<UnityEngine.Object> cachedTargets = new HashSet<UnityEngine.Object>();
        /// <summary>隠している描画（パーティクル・メッシュの Spine。表示していたもの）</summary>
        private readonly List<Renderer> disabledRenderers = new List<Renderer>();
        private bool isHidden = false;
        private float rescanTimer = 0f;

        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        /// <summary>ブロックの経路の線の非公開の欄（常に表示する）</summary>
        private static readonly FieldInfo blockLineRootField = typeof(Block).GetField("lineRoot", PrivateInstance);
        private static readonly FieldInfo blockCellPathImageField = typeof(Block).GetField("cellPathImage", PrivateInstance);
        private static readonly FieldInfo blockPathImageField = typeof(Block).GetField("pathImage", PrivateInstance);
        /// <summary>常に表示する経路の線の場所（隠さない）</summary>
        private readonly List<Transform> keptRoots = new List<Transform>();

        /// <summary>
        /// 起動後に作る（シーンが変わっても1つだけ）
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void create()
        {
            if (FindAnyObjectByType<DebugVisualHider>() != null)
            {
                return;
            }
            var go = new GameObject("DebugVisualHider");
            go.AddComponent<DebugVisualHider>();
            DontDestroyOnLoad(go);
        }

        /// <summary>
        /// シーン読み込みの通知を受ける
        /// </summary>
        private void OnEnable()
        {
            SceneManager.sceneLoaded += onSceneLoaded;
        }

        /// <summary>
        /// 通知を外す
        /// </summary>
        private void OnDisable()
        {
            SceneManager.sceneLoaded -= onSceneLoaded;
        }

        /// <summary>
        /// H で切り替え、隠している間は新しい見た目を探して透明度を 0 に保つ
        /// </summary>
        private void Update()
        {
            if (Input.GetKeyDown(ToggleKey))
            {
                if (isHidden)
                {
                    restore();
                }
                else
                {
                    isHidden = true;
                    rescan();
                }
            }

            if (!isHidden)
            {
                return;
            }

            rescanTimer -= Time.unscaledDeltaTime;
            if (rescanTimer <= 0f)
            {
                rescanTimer = RescanInterval;
                rescan();
            }
            applyAlpha(0f);
            hideRenderers();
        }

        /// <summary>
        /// 絵・文字・Spine・パーティクルを探して、まだ覚えていないものを覚える
        /// </summary>
        private void rescan()
        {
            refreshKeptRoots();

            foreach (ParticleSystemRenderer renderer in FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                addRenderer(renderer);
            }

            foreach (SpineFreeLib.SpineFreeAnimation spine in FindObjectsByType<SpineFreeLib.SpineFreeAnimation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                addRenderer(spine.GetComponent<MeshRenderer>());
            }

            // UI の Spine は頂点の色を使わないので、CanvasRenderer の透明度で隠す
            foreach (SpineFreeLib.UISpineGraphic spine in FindObjectsByType<SpineFreeLib.UISpineGraphic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cachedTargets.Contains(spine) || isExcluded(spine.transform))
                {
                    continue;
                }
                CanvasRenderer canvas = spine.canvasRenderer;
                cache(spine, canvas.GetAlpha(), a => canvas.SetAlpha(a));
            }

            foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cachedTargets.Contains(text) || isExcluded(text.transform))
                {
                    continue;
                }
                cache(text, text.color.a, a =>
                {
                    Color c = text.color;
                    c.a = a;
                    text.color = c;
                });
            }

            foreach (Graphic graphic in FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (graphic is TMP_Text || cachedTargets.Contains(graphic) || isExcluded(graphic.transform))
                {
                    continue;
                }
                cache(graphic, graphic.color.a, a =>
                {
                    Color c = graphic.color;
                    c.a = a;
                    graphic.color = c;
                });
            }

            foreach (SpriteRenderer sprite in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cachedTargets.Contains(sprite) || isExcluded(sprite.transform))
                {
                    continue;
                }
                cache(sprite, sprite.color.a, a =>
                {
                    Color c = sprite.color;
                    c.a = a;
                    sprite.color = c;
                });
            }

            foreach (TextMesh textMesh in FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cachedTargets.Contains(textMesh) || isExcluded(textMesh.transform))
                {
                    continue;
                }
                cache(textMesh, textMesh.color.a, a =>
                {
                    Color c = textMesh.color;
                    c.a = a;
                    textMesh.color = c;
                });
            }
        }

        /// <summary>
        /// ブロックの経路の線の場所を集める（Block.cs は変えず、非公開の欄を読む）
        /// </summary>
        private void refreshKeptRoots()
        {
            keptRoots.Clear();
            foreach (Block block in FindObjectsByType<Block>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                addKeptRoot(blockLineRootField.GetValue(block));
                addKeptRoot(blockCellPathImageField.GetValue(block));
                addKeptRoot(blockPathImageField.GetValue(block));
            }
        }

        /// <summary>
        /// 常に表示する場所を一つ足す（無ければ何もしない）
        /// </summary>
        /// <param name="_value"></param>
        private void addKeptRoot(object _value)
        {
            if (_value is Component component && component != null)
            {
                keptRoots.Add(component.transform);
            }
            else if (_value is GameObject go && go != null)
            {
                keptRoots.Add(go.transform);
            }
        }

        /// <summary>
        /// 描画を覚えて、表示中のものは隠す対象にする
        /// </summary>
        /// <param name="_renderer"></param>
        private void addRenderer(Renderer _renderer)
        {
            if (_renderer == null || !_renderer.enabled || cachedTargets.Contains(_renderer) || isExcluded(_renderer.transform))
            {
                return;
            }
            cachedTargets.Add(_renderer);
            disabledRenderers.Add(_renderer);
        }

        /// <summary>
        /// 元の透明度と表示に戻して、覚えたものを消す
        /// </summary>
        private void restore()
        {
            foreach (CachedVisual visual in visuals)
            {
                if (visual.Target != null)
                {
                    visual.SetAlpha(visual.Alpha);
                }
            }
            foreach (Renderer renderer in disabledRenderers)
            {
                if (renderer != null)
                {
                    renderer.enabled = true;
                }
            }
            clearCache();
            isHidden = false;
        }

        /// <summary>
        /// 覚えた描画を切る（消えたものは外す）
        /// </summary>
        private void hideRenderers()
        {
            for (int i = disabledRenderers.Count - 1; i >= 0; i--)
            {
                if (disabledRenderers[i] == null)
                {
                    disabledRenderers.RemoveAt(i);
                    continue;
                }
                disabledRenderers[i].enabled = false;
            }
        }

        /// <summary>
        /// 覚えた見た目の透明度を変える（消えたものは外す）
        /// </summary>
        /// <param name="_alpha"></param>
        private void applyAlpha(float _alpha)
        {
            for (int i = visuals.Count - 1; i >= 0; i--)
            {
                CachedVisual visual = visuals[i];
                if (visual.Target == null)
                {
                    visuals.RemoveAt(i);
                    cachedTargets.Remove(visual.Target);
                    continue;
                }
                visual.SetAlpha(_alpha);
            }
        }

        /// <summary>
        /// 見た目を覚える
        /// </summary>
        /// <param name="_target"></param>
        /// <param name="_alpha"></param>
        /// <param name="_setAlpha"></param>
        private void cache(UnityEngine.Object _target, float _alpha, Action<float> _setAlpha)
        {
            cachedTargets.Add(_target);
            visuals.Add(new CachedVisual { Target = _target, Alpha = _alpha, SetAlpha = _setAlpha });
        }

        /// <summary>
        /// 覚えたものをすべて消す
        /// </summary>
        private void clearCache()
        {
            visuals.Clear();
            disabledRenderers.Clear();
            cachedTargets.Clear();
        }

        /// <summary>
        /// 隠さないものか（このデバッグ機能の UI、ブロックの経路の線）
        /// </summary>
        /// <param name="_target"></param>
        private bool isExcluded(Transform _target)
        {
            if (_target.IsChildOf(transform))
            {
                return true;
            }
            foreach (Transform root in keptRoots)
            {
                if (root != null && _target.IsChildOf(root))
                {
                    return true;
                }
            }
            DebugOverlay overlay = FindAnyObjectByType<DebugOverlay>();
            return overlay != null && _target.IsChildOf(overlay.transform);
        }

        /// <summary>
        /// シーンが変わったら覚えたものを捨て、表示に戻して終わる
        /// </summary>
        /// <param name="_scene"></param>
        /// <param name="_mode"></param>
        private void onSceneLoaded(Scene _scene, LoadSceneMode _mode)
        {
            clearCache();
            isHidden = false;
        }
    }
}
#endif
