using System;
using SurfaceTool.GameSession.Presentation.Presenters;
using UnityEngine;

namespace SurfaceTool.GameSession.Presentation.Views
{
    /// <summary>Forwards Unity lifecycle boundaries to the synchronous persistence presenter.</summary>
    public sealed class ApplicationLifecycleView : MonoBehaviour
    {
        private PersistencePresenter _presenter;

        /// <summary>Binds the persistence presenter to Unity application lifecycle callbacks.</summary>
        public void Bind(PersistencePresenter presenter)
        {
            _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
        }

        public void Unbind()
        {
            _presenter = null;
        }

        private void OnApplicationQuit()
        {
            _presenter?.OnApplicationQuit();
        }
    }
}
