using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// 透明度をゆっくり往復させる（ping-pong）ための計算。_min から 1 まで行き来する
    /// </summary>
    public static class TweenAlpha
    {
        /// <summary>
        /// 時刻から、その時の透明度を返す（往復の速さは _speed、一番薄い値は _min）
        /// </summary>
        /// <param name="_time"></param>
        /// <param name="_speed"></param>
        /// <param name="_min"></param>
        public static float PingPong(float _time, float _speed, float _min)
        {
            return Mathf.Lerp(_min, 1f, Mathf.PingPong(_time * _speed, 1f));
        }

        /// <summary>
        /// 色はそのままで透明度だけ変える
        /// </summary>
        /// <param name="_graphic"></param>
        /// <param name="_alpha"></param>
        public static void SetAlpha(Graphic _graphic, float _alpha)
        {
            Color color = _graphic.color;
            color.a = _alpha;
            _graphic.color = color;
        }
    }
}
