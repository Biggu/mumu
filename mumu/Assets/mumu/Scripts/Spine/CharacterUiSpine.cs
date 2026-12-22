using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using mumu;
using SpineFreeLib;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class CharacterUiSpine : MonoBehaviour
{
    [SerializeField] private int id = 1;
    [SerializeField] private string resourceRoot = "Spine/";
    [SerializeField] private string atlasPath = "data/character.atlas";
    [SerializeField] private string motionPath = "data/character_motion";
    [SerializeField] private string texturePath = "{id}/c_{id}";
    [SerializeField] private float stopDistance = 4f;
    [SerializeField] private float runMultiplier = 2f;
    [SerializeField] private float runDistance = 200f;
    [SerializeField] private float acceleration = 1500f;
    [SerializeField] private float startDuration = 0.4f;
    [SerializeField] private float startRatio = 0.5f;
    [SerializeField] private float minPlaybackRate = 0.7f;
    [SerializeField] private float mixDuration = 0.15f;
    [SerializeField] private float idleMin = 3f;
    [SerializeField] private float idleMax = 6f;
    [SerializeField] private float variantMin = 2f;
    [SerializeField] private float variantMax = 4f;
    /// <summary>読み込み後に待機の動きを自動で流すか（false なら呼び出し側が PlayMotion で動きを決める）</summary>
    [SerializeField] private bool autoIdle = false;

    private const string IdleKey = CommonDefine.Motion.IdleFront;
    private const float ArriveEpsilon = 0.01f;

    private static readonly Dictionary<string, string> walkKeys = new Dictionary<string, string>
    {
        { CommonDefine.Motion.Front, CommonDefine.Motion.WalkFront },
        { CommonDefine.Motion.Rear, CommonDefine.Motion.WalkRear },
        { CommonDefine.Motion.Left, CommonDefine.Motion.WalkLeft },
        { CommonDefine.Motion.Right, CommonDefine.Motion.WalkRight },
    };

    private static readonly Dictionary<string, string> runKeys = new Dictionary<string, string>
    {
        { CommonDefine.Motion.Front, CommonDefine.Motion.RunFront },
        { CommonDefine.Motion.Rear, CommonDefine.Motion.RunRear },
        { CommonDefine.Motion.Left, CommonDefine.Motion.RunLeft },
        { CommonDefine.Motion.Right, CommonDefine.Motion.RunRight },
    };

    public event System.Action OnMoveStarted;
    public event System.Action OnArrived;

    /// <summary>待機の合間に流す動き</summary>
    private static readonly string[] variantMotions = { CommonDefine.Motion.SitFront, CommonDefine.Motion.HappyFront, CommonDefine.Motion.HappySitFront };

    private UISpineManager manager = null;
    private RectTransform rt = null;
    private readonly Queue<Vector2> waypoints = new Queue<Vector2>();
    private readonly List<string> idleVariants = new List<string>();
    private CancellationTokenSource idleCts = null;
    private bool loopRunning = false;
    private float speed = 0f;
    private float currentSpeed = 0f;
    private Vector2 heading = Vector2.zero;
    private bool running = false;
    private float moveTime = 0f;
    private string facing = CommonDefine.Motion.Front;
    private string currentMotion = "";

    /// <summary>
    /// 対象の画像を隠して Spine を付け、キャラクターを読み込む（Setup 済みなら作り直す）
    /// </summary>
    /// <param name="_target"></param>
    /// <param name="_characterId"></param>
    public static CharacterUiSpine Attach(GameObject _target, int _characterId)
    {
        _target.GetComponent<Image>().enabled = false;
        CharacterUiSpine spine = _target.GetComponent<CharacterUiSpine>();
        if (spine == null)
        {
            spine = _target.AddComponent<CharacterUiSpine>();
        }
        spine.Setup(_characterId);
        return spine;
    }

    /// <summary>
    /// 自分の RectTransform を取っておく
    /// </summary>
    private void Awake()
    {
        rt = (RectTransform)transform;
    }

    /// <summary>
    /// キャラクターを読み込んで表示する
    /// </summary>
    /// <param name="_id"></param>
    public void Setup(int _id)
    {
        ensureManager();
        id = _id;
        manager.SetAssets(
            Resources.Load<TextAsset>(resourceRoot + atlasPath),
            Resources.Load<Texture2D>(resourceRoot + resolveId(texturePath)),
            Resources.Load<TextAsset>(resourceRoot + motionPath));
        manager.Load();
        manager.Show();
        manager.MixDuration = mixDuration;
        buildIdleVariants();
        refreshIdle();
    }

    /// <summary>
    /// 動きを再生する（自動の待機は止まる。_playbackRate は再生の速さ）
    /// </summary>
    /// <param name="_motion"></param>
    /// <param name="_playbackRate"></param>
    public void PlayMotion(string _motion, float _playbackRate = 1f)
    {
        stopIdle();
        manager.PlaybackRate = _playbackRate;
        playMotion(_motion);
    }

    /// <summary>
    /// 歩く目標を追加する（歩き中は自動の待機を止める）
    /// </summary>
    /// <param name="_localTarget"></param>
    /// <param name="_speed"></param>
    /// <param name="_replace"></param>
    public void MoveTo(Vector2 _localTarget, float _speed, bool _replace = false)
    {
        if (_speed <= 0f) return;
        if (_replace) waypoints.Clear();
        speed = _speed;
        waypoints.Enqueue(_localTarget);

        if (loopRunning) return;
        loopRunning = true;
        stopIdle();
        running = false;
        moveTime = 0f;
        OnMoveStarted?.Invoke();
        moveLoop(destroyCancellationToken).Forget();
    }

    /// <summary>
    /// マネージャーを作る（Awake より前に Setup されても作れるように）
    /// </summary>
    private void ensureManager()
    {
        if (manager != null)
        {
            return;
        }
        manager = gameObject.AddComponent<UISpineManager>();
    }

    /// <summary>
    /// 自動の待機を設定どおりにし直す
    /// </summary>
    private void refreshIdle()
    {
        stopIdle();
        if (autoIdle && manager != null)
        {
            startIdle();
        }
    }

    /// <summary>
    /// 目標へ進み続ける（止まったら待機に戻す）
    /// </summary>
    /// <param name="_ct"></param>
    private async UniTaskVoid moveLoop(CancellationToken _ct)
    {
        while (!_ct.IsCancellationRequested)
        {
            dropReachedWaypoints();
            if (waypoints.Count == 0 && currentSpeed <= 0f) break;
            step();
            await UniTask.Yield(PlayerLoopTiming.Update, _ct);
        }

        loopRunning = false;
        running = false;
        refreshIdle();
    }

    /// <summary>
    /// 1 フレームぶん進める（歩き・走り・減速を合わせる）
    /// </summary>
    private void step()
    {
        var dt = Time.deltaTime;

        if (waypoints.Count == 0)
        {
            coast(dt);
            return;
        }

        moveTime += dt;

        var next = waypoints.Peek();
        var delta = next - rt.anchoredPosition;
        var dist = delta.magnitude;
        heading = delta.normalized;
        facing = directionOf(delta);

        // walk first, switch to run once up to speed and the whole route is still long
        var remaining = remainingDistance();
        if (!running && remaining > runDistance && currentSpeed >= speed * 0.95f) running = true;
        else if (running && remaining < runDistance * 0.8f) running = false;

        var cruise = running ? speed * runMultiplier : speed;

        // quick ease-out kick at the start, brake only before the last point
        var x = Mathf.Clamp01(moveTime / startDuration);
        var ramp = startRatio + (1f - startRatio) * (1f - (1f - x) * (1f - x));
        var brakeDistance = currentSpeed * currentSpeed / (2f * acceleration);
        var braking = waypoints.Count == 1 && dist <= brakeDistance;
        var wanted = braking ? 0f : cruise * ramp;
        currentSpeed = Mathf.MoveTowards(currentSpeed, wanted, acceleration * dt);

        rt.anchoredPosition = Vector2.MoveTowards(rt.anchoredPosition, next, currentSpeed * dt);
        var rate = currentSpeed / cruise;
        manager.PlaybackRate = braking ? rate : Mathf.Max(rate, minPlaybackRate);
        playMotion(running ? runKeys[facing] : walkKeys[facing]);
    }

    /// <summary>
    /// 目標が無くなった後、惰性で止める
    /// </summary>
    /// <param name="_dt"></param>
    private void coast(float _dt)
    {
        var cruise = running ? speed * runMultiplier : speed;
        currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, acceleration * _dt);
        rt.anchoredPosition += heading * currentSpeed * _dt;
        manager.PlaybackRate = currentSpeed / cruise;
        playMotion(running ? runKeys[facing] : walkKeys[facing]);
    }

    /// <summary>
    /// 着いた目標を外す（最後の目標に着いたら到着を通知）
    /// </summary>
    private void dropReachedWaypoints()
    {
        while (waypoints.Count > 0)
        {
            var last = waypoints.Count == 1;
            var reach = last ? ArriveEpsilon : stopDistance;
            if ((waypoints.Peek() - rt.anchoredPosition).magnitude > reach) return;

            waypoints.Dequeue();
            if (last)
            {
                currentSpeed = 0f;
                OnArrived?.Invoke();
            }
        }
    }

    /// <summary>
    /// 残りの経路の長さ
    /// </summary>
    private float remainingDistance()
    {
        var total = 0f;
        var from = rt.anchoredPosition;
        foreach (var p in waypoints)
        {
            total += (p - from).magnitude;
            from = p;
        }
        return total;
    }

    /// <summary>
    /// 待機の動きを始める
    /// </summary>
    private void startIdle()
    {
        idleCts = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        idleLoop(idleCts.Token).Forget();
    }

    /// <summary>
    /// 待機の動きを止める
    /// </summary>
    private void stopIdle()
    {
        if (idleCts == null) return;
        idleCts.Cancel();
        idleCts.Dispose();
        idleCts = null;
    }

    /// <summary>
    /// 待機の動きを続ける（時々、別の待機の動きを挟む）
    /// </summary>
    /// <param name="_ct"></param>
    private async UniTaskVoid idleLoop(CancellationToken _ct)
    {
        manager.PlaybackRate = 1f;
        playMotion(IdleKey);
        if (idleVariants.Count == 0) return;

        while (true)
        {
            await UniTask.Delay(System.TimeSpan.FromSeconds(Random.Range(idleMin, idleMax)), cancellationToken: _ct);
            playMotion(idleVariants[Random.Range(0, idleVariants.Count)]);
            await UniTask.Delay(System.TimeSpan.FromSeconds(Random.Range(variantMin, variantMax)), cancellationToken: _ct);
            playMotion(IdleKey);
        }
    }

    /// <summary>
    /// {id} を番号に置き換える
    /// </summary>
    /// <param name="_pattern"></param>
    private string resolveId(string _pattern)
    {
        return _pattern.Replace("{id}", id.ToString("D6"));
    }

    /// <summary>
    /// 待機の別の動きを、このキャラが持つものだけに絞る
    /// </summary>
    private void buildIdleVariants()
    {
        idleVariants.Clear();
        foreach (var key in variantMotions)
        {
            if (manager.MotionNames.Contains(key)) idleVariants.Add(key);
        }
    }

    /// <summary>
    /// 移動の向きを、左・右・背面・正面のいずれかにする
    /// </summary>
    /// <param name="_delta"></param>
    private static string directionOf(Vector2 _delta)
    {
        if (Mathf.Abs(_delta.x) >= Mathf.Abs(_delta.y)) return _delta.x < 0 ? CommonDefine.Motion.Left : CommonDefine.Motion.Right;
        return _delta.y > 0 ? CommonDefine.Motion.Rear : CommonDefine.Motion.Front;
    }

    /// <summary>
    /// 違う動きの時だけ再生する
    /// </summary>
    /// <param name="_motion"></param>
    private void playMotion(string _motion)
    {
        if (_motion == currentMotion) return;
        currentMotion = _motion;
        manager.Play(_motion);
    }
}
