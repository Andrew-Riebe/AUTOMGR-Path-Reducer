using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace PathReducer.Acam
{
    /// <summary>
    /// Collects COM objects so they are all released together, when the scope is disposed. Add every COM
    /// object you got from ALPHACAM that you don't hand back to the caller or keep in a collection.
    /// </summary>
    internal sealed class ComScope : IDisposable
    {
        readonly List<object> _objects = new List<object>();

        /// <summary>Remembers <paramref name="obj"/> for release (if it is a COM object) and returns it.</summary>
        public T Add<T>(T obj) where T : class
        {
            if (obj != null && Marshal.IsComObject(obj))
                _objects.Add(obj);
            return obj;
        }

        public void Dispose()
        {
            // Release in reverse order: objects obtained later may depend on earlier ones.
            for (int i = _objects.Count - 1; i >= 0; i--)
            {
                try { Marshal.ReleaseComObject(_objects[i]); }
                catch (ArgumentException) { /* already released */ }
            }
            _objects.Clear();
        }
    }
}
