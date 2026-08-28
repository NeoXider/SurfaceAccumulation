using UnityEngine;

namespace SurfaceTool.GameSession.Presentation.Views
{
    /// <summary>Renders cached presenter text and contains no gameplay decisions.</summary>
    public sealed class HudView : MonoBehaviour, IHudView
    {
        private static readonly Rect BoxRect = new Rect(16f, 16f, 430f, 126f);
        private static readonly Rect ProgressRect = new Rect(32f, 30f, 400f, 22f);
        private static readonly Rect RoundRect = new Rect(32f, 54f, 400f, 22f);
        private static readonly Rect PersistenceRect = new Rect(32f, 78f, 400f, 22f);
        private static readonly Rect ControlsRect = new Rect(32f, 104f, 400f, 22f);
        private static readonly GUIContent EmptyContent = new GUIContent(string.Empty);
        private static readonly GUIContent ControlsContent = new GUIContent(
            "WASD Move | Space Accumulate | R Restart | F5/F9 Save/Load");
        private readonly GUIContent _progressContent = new GUIContent();
        private readonly GUIContent _roundContent = new GUIContent();
        private readonly GUIContent _persistenceContent = new GUIContent();

        /// <inheritdoc />
        public void Render(HudPresentationState state)
        {
            _progressContent.text = state.ProgressText;
            _roundContent.text = state.RoundText;
            _persistenceContent.text = state.PersistenceText;
        }

        private void OnGUI()
        {
            GUI.Box(BoxRect, EmptyContent);
            GUI.Label(ProgressRect, _progressContent);
            GUI.Label(RoundRect, _roundContent);
            GUI.Label(PersistenceRect, _persistenceContent);
            GUI.Label(ControlsRect, ControlsContent);
        }
    }
}
