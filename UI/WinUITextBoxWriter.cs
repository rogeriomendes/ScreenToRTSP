using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Controls;

namespace ScreenToRTSP.UI
{
    public sealed class WinUITextBoxWriter : TextWriter
    {
        private readonly TextBox _textBox;
        private readonly DispatcherQueue _dispatcher;
        private readonly int _maxLines;
        private readonly Func<bool> _isVisibleProvider;
        private readonly Queue<string> _lines = new Queue<string>();
        private readonly StringBuilder _currentLine = new StringBuilder();
        private readonly object _sync = new object();
        private bool _uiUpdatePending = false;
        private bool _isDirty = false;
        private long _lastUiFlushTick = 0;
        private string _cachedSnapshot;

        public WinUITextBoxWriter(TextBox textBox, DispatcherQueue dispatcher, int maxLines = 300, Func<bool> isVisibleProvider = null)
        {
            _textBox = textBox;
            _dispatcher = dispatcher;
            _maxLines = Math.Max(10, maxLines);
            _isVisibleProvider = isVisibleProvider;
        }

        public void Clear()
        {
            lock (_sync)
            {
                _lines.Clear();
                _currentLine.Clear();
                _isDirty = false;
                _cachedSnapshot = string.Empty;
            }
        }

        public string GetSnapshot()
        {
            lock (_sync)
            {
                if (_cachedSnapshot != null) return _cachedSnapshot;

                var sb = new StringBuilder(_lines.Count * 64);
                foreach (var line in _lines)
                {
                    sb.AppendLine(line);
                }
                if (_currentLine.Length > 0)
                {
                    sb.Append(_currentLine);
                }
                _cachedSnapshot = sb.ToString();
                return _cachedSnapshot;
            }
        }

        public void FlushToUI()
        {
            if (_dispatcher == null) return;
            _dispatcher.TryEnqueue(() =>
            {
                string snapshot;
                lock (_sync)
                {
                    _uiUpdatePending = false;
                    _isDirty = false;
                    _lastUiFlushTick = Environment.TickCount64;
                }
                snapshot = GetSnapshot();
                try
                {
                    _textBox.Text = snapshot;
                    _textBox.SelectionStart = snapshot.Length;
                }
                catch { }
            });
        }

        public override void Write(char value) => Write(value.ToString());

        public override void Write(string value)
        {
            if (string.IsNullOrEmpty(value) || _dispatcher == null) return;

            bool shouldSchedule = false;
            lock (_sync)
            {
                for (int i = 0; i < value.Length; i++)
                {
                    char c = value[i];
                    if (c == '\r') continue;
                    if (c == '\n')
                    {
                        _lines.Enqueue(_currentLine.ToString());
                        _currentLine.Clear();
                        while (_lines.Count > _maxLines)
                        {
                            _lines.Dequeue();
                        }
                    }
                    else
                    {
                        _currentLine.Append(c);
                    }
                }

                _isDirty = true;
                _cachedSnapshot = null;
                long now = Environment.TickCount64;
                if (!_uiUpdatePending && (now - _lastUiFlushTick) >= 200)
                {
                    _uiUpdatePending = true;
                    shouldSchedule = true;
                }
            }

            if (shouldSchedule)
            {
                _dispatcher.TryEnqueue(() =>
                {
                    if (_isVisibleProvider != null && !_isVisibleProvider())
                    {
                        lock (_sync)
                        {
                            _uiUpdatePending = false;
                        }
                        return;
                    }

                    string snapshot;
                    lock (_sync)
                    {
                        if (!_isDirty)
                        {
                            _uiUpdatePending = false;
                            return;
                        }
                        _uiUpdatePending = false;
                        _isDirty = false;
                        _lastUiFlushTick = Environment.TickCount64;
                    }

                    snapshot = GetSnapshot();
                    try
                    {
                        _textBox.Text = snapshot;
                        _textBox.SelectionStart = snapshot.Length;
                    }
                    catch { }
                });
            }
        }

        public override Encoding Encoding => Encoding.UTF8;
    }
}
