using System;
using AlphaCAMMill;

namespace PathReducer.Acam
{
    /// <summary>
    /// Switches off undo and screen / project-bar updates while a lot of geometry changes (much faster),
    /// and switches them back on when disposed, even after an error.
    /// </summary>
    internal sealed class ViewUpdateSuspender : IDisposable
    {
        readonly App _app;

        public ViewUpdateSuspender(App app)
        {
            _app = app;
            Set(false);
        }

        public void Dispose() => Set(true);

        void Set(bool enable)
        {
            using (var scope = new ComScope())
            {
                _app.DisableUndo = !enable;
                scope.Add(_app.Frame).ProjectBarUpdating = enable;

                Drawing drawing = scope.Add(_app.ActiveDrawing);
                drawing.ScreenUpdating = enable;
                if (enable)
                    drawing.RedrawShadedViews();
            }
        }
    }
}
