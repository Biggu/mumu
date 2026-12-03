using UnityEngine;

namespace mumu
{
    /// <summary>
    /// おにわの入力の受け口。カメラは固定のため、動かす・拡大縮小する操作はない（呼び出し互換のため残す）
    /// </summary>
    public class GardenInputController : MonoBehaviour
    {
        private MapViewController view = null;

        /// <summary>
        /// カメラを受け取る（固定カメラのため操作には使わない）
        /// </summary>
        /// <param name="_view"></param>
        public void Setup(MapViewController _view)
        {
            view = _view;
        }
    }
}
