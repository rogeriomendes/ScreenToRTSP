namespace ScreenToRTSP.UI.Web
{
    internal static class WebPanelStyles
    {
        public static string GetCss() => @"                                    :root {
                                        color-scheme: dark;
                                        --bg-canvas: #070707;
                                        --bg-sheet: #121212;
                                        --bg-card: #181818;
                                        --bg-card-hover: #222222;
                                        --bg-input: #242424;
                                        --border-sheet: #222222;
                                        --border-card: #282828;
                                        --border-input: #333333;
                                        --accent-green: #16a34a;
                                        --accent-green-bright: #22c55e;
                                        --accent-green-glow: rgba(34, 197, 94, 0.25);
                                        --danger-red: #e11d48;
                                        --text-primary: #ffffff;
                                        --text-secondary: #a3a3a3;
                                        --text-muted: #737373;
                                    }

                                    body.theme-light {
                                        color-scheme: light;
                                        --bg-canvas: #f4f4f5;
                                        --bg-sheet: #ffffff;
                                        --bg-card: #f9fafb;
                                        --bg-card-hover: #f3f4f6;
                                        --bg-input: #ffffff;
                                        --border-sheet: #e4e4e7;
                                        --border-card: #e5e7eb;
                                        --border-input: #d1d5db;
                                        --accent-green: #16a34a;
                                        --accent-green-bright: #15803d;
                                        --accent-green-glow: rgba(22, 163, 74, 0.2);
                                        --danger-red: #dc2626;
                                        --text-primary: #111827;
                                        --text-secondary: #4b5563;
                                        --text-muted: #9ca3af;
                                    }

                                    body.theme-dark {
                                        color-scheme: dark;
                                    }

                                    @media (prefers-color-scheme: light) {
                                        body.theme-system {
                                            color-scheme: light;
                                            --bg-canvas: #f4f4f5;
                                            --bg-sheet: #ffffff;
                                            --bg-card: #f9fafb;
                                            --bg-card-hover: #f3f4f6;
                                            --bg-input: #ffffff;
                                            --border-sheet: #e4e4e7;
                                            --border-card: #e5e7eb;
                                            --border-input: #d1d5db;
                                            --accent-green: #16a34a;
                                            --accent-green-bright: #15803d;
                                            --accent-green-glow: rgba(22, 163, 74, 0.2);
                                            --danger-red: #dc2626;
                                            --text-primary: #111827;
                                            --text-secondary: #4b5563;
                                            --text-muted: #9ca3af;
                                        }
                                    }

                                    @media (prefers-color-scheme: dark) {
                                        body.theme-system {
                                            color-scheme: dark;
                                        }
                                    }

                                    * { box-sizing: border-box; }
                                    html, body {
                                        width: 100%;
                                        height: 100%;
                                        margin: 0;
                                        padding: 0;
                                        overflow: hidden;
                                        font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif;
                                        background: var(--bg-canvas);
                                        color: var(--text-primary);
                                        transition: background 0.25s, color 0.25s;
                                    } 

                                    .app-layout {
                                        display: flex;
                                        flex-direction: column;
                                        width: 100vw;
                                        height: 100vh;
                                        overflow: hidden;
                                        background: var(--bg-canvas);
                                    }

                                    /* Top Custom Titlebar */
                                    .app-titlebar {
                                        display: flex;
                                        align-items: center;
                                        justify-content: space-between;
                                        padding: 0 24px;
                                        height: 52px;
                                        background: #000000;
                                        border-bottom: 1px solid var(--border-sheet);
                                        flex-shrink: 0;
                                        z-index: 10;
                                    }

                                    .brand-area {
                                        display: flex;
                                        align-items: center;
                                        gap: 12px;
                                    }

                                    .app-icon {
                                        width: 24px;
                                        height: 24px;
                                        object-fit: contain;
                                    }

                                    .app-name {
                                        font-size: 15px;
                                        font-weight: 700;
                                        color: var(--accent-green-bright);
                                        letter-spacing: -0.2px;
                                    }

                                    .app-desc {
                                        font-size: 13px;
                                        color: var(--text-secondary);
                                    }

                                    .badge-streaming {
                                        display: inline-flex;
                                        align-items: center;
                                        gap: 6px;
                                        background: #162E1E;
                                        border: 1px solid #22C55E;
                                        color: #22C55E;
                                        font-size: 11px;
                                        font-weight: 700;
                                        padding: 4px 10px;
                                        border-radius: 12px;
                                        letter-spacing: 0.5px;
                                    }

                                    .header-actions {
                                        display: flex;
                                        align-items: center;
                                        gap: 12px;
                                    }

                                    .toast-pill {
                                        display: inline-flex;
                                        align-items: center;
                                        gap: 7px;
                                        padding: 5px 14px;
                                        border-radius: 14px;
                                        font-size: 12px;
                                        font-weight: 600;
                                        letter-spacing: -0.1px;
                                        animation: toastFadeIn 0.25s ease-out;
                                        transition: opacity 0.35s ease, transform 0.35s ease;
                                    }

                                    @keyframes toastFadeIn {
                                        from { opacity: 0; transform: translateY(-4px); }
                                        to { opacity: 1; transform: translateY(0); }
                                    }

                                    .toast-pill.toast-success {
                                        background: #14291a;
                                        border: 1px solid #22c55e;
                                        color: #4ade80;
                                    }

                                    .toast-pill.toast-info {
                                        background: #102136;
                                        border: 1px solid #3b82f6;
                                        color: #60a5fa;
                                    }

                                    .toast-pill.toast-warning {
                                        background: #2b220c;
                                        border: 1px solid #eab308;
                                        color: #fde047;
                                    }

                                    .toast-pill.toast-error {
                                        background: #2a1515;
                                        border: 1px solid #ef4444;
                                        color: #fca5a5;
                                    }

                                    body.theme-light .toast-pill.toast-success {
                                        background: #ecfdf5;
                                        border-color: #86efac;
                                        color: #15803d;
                                    }
                                    body.theme-light .toast-pill.toast-info {
                                        background: #eff6ff;
                                        border-color: #93c5fd;
                                        color: #1d4ed8;
                                    }
                                    body.theme-light .toast-pill.toast-warning {
                                        background: #fefce8;
                                        border-color: #fde047;
                                        color: #a16207;
                                    }
                                    body.theme-light .toast-pill.toast-error {
                                        background: #fef2f2;
                                        border-color: #fca5a5;
                                        color: #b91c1c;
                                    }

                                    /* Main Layout: Sidebar + Content Area */
                                    .app-main {
                                        display: flex;
                                        flex: 1;
                                        overflow: hidden;
                                    }

                                    .app-sidebar {
                                        width: 220px;
                                        background: #000000;
                                        border-right: 1px solid var(--border-sheet);
                                        padding: 20px 12px;
                                        display: flex;
                                        flex-direction: column;
                                        gap: 4px;
                                        flex-shrink: 0;
                                        overflow-y: auto;
                                    }

                                    .nav-item {
                                        display: flex;
                                        align-items: center;
                                        gap: 12px;
                                        padding: 10px 14px;
                                        border-radius: 8px;
                                        font-size: 13px;
                                        font-weight: 600;
                                        color: var(--text-secondary);
                                        background: transparent;
                                        border: none;
                                        cursor: pointer;
                                        width: 100%;
                                        text-align: left;
                                        transition: background 0.15s, color 0.15s;
                                    }
                                    .nav-item:hover {
                                        background: var(--bg-card);
                                        color: var(--text-primary);
                                    }
                                    .nav-item.active {
                                        background: var(--bg-card);
                                        color: var(--accent-green-bright);
                                        border-left: 3px solid var(--accent-green);
                                        padding-left: 11px;
                                    }

                                    .nav-icon {
                                        font-size: 16px;
                                        line-height: 1;
                                        width: 20px;
                                        text-align: center;
                                    }

                                    .nav-label {
                                        flex: 1;
                                    }

                                    /* Right Content Area */
                                    .app-content {
                                        flex: 1;
                                        padding: 32px 40px;
                                        overflow-y: auto;
                                        background: var(--bg-sheet);
                                    }

                                    .content-container {
                                        max-width: 880px;
                                        margin: 0 auto;
                                    }

                                    .page-title {
                                        margin: 0 0 16px 0;
                                        font-size: 20px;
                                        font-weight: 700;
                                        color: var(--text-primary);
                                        letter-spacing: -0.3px;
                                    }

                                    .tabcontent {
                                        display: none;
                                        animation: fadeEffect 0.2s ease;
                                    }
                                    @keyframes fadeEffect {
                                        from { opacity: 0; transform: translateY(4px); }
                                        to { opacity: 1; transform: translateY(0); }
                                    }

                                    /* Settings Cards */
                                    .settings-card {
                                        background: var(--bg-card);
                                        border: 1px solid var(--border-card);
                                        border-radius: 10px;
                                        padding: 14px 18px;
                                        margin-bottom: 8px;
                                        display: flex;
                                        align-items: center;
                                        justify-content: space-between;
                                        gap: 16px;
                                        text-decoration: none;
                                        color: inherit;
                                        transition: background 0.15s, border-color 0.15s;
                                    }
                                    .settings-card:hover {
                                        background: var(--bg-card-hover);
                                        border-color: #383838;
                                    }
                                    .settings-card-left {
                                        display: flex;
                                        align-items: center;
                                        gap: 14px;
                                        flex: 1;
                                    }
                                    .settings-card-icon {
                                        font-size: 18px;
                                        line-height: 1;
                                        width: 24px;
                                        text-align: center;
                                        color: var(--accent-green-bright);
                                        flex-shrink: 0;
                                    }
                                    .settings-card-title {
                                        font-weight: 600;
                                        font-size: 13.5px;
                                        color: var(--text-primary);
                                    }
                                    .settings-card-desc {
                                        font-size: 12px;
                                        color: var(--text-secondary);
                                        margin-top: 2px;
                                    }
                                    .settings-card-right {
                                        font-size: 13px;
                                        color: var(--text-secondary);
                                        display: flex;
                                        align-items: center;
                                        gap: 8px;
                                        flex-shrink: 0;
                                    }
                                    .settings-card-value {
                                        font-weight: 600;
                                        color: var(--text-primary);
                                    }
                                    .badge-update {
                                        color: #ef4444;
                                        font-weight: 700;
                                    }
                                    /* Dashboard Cards (matching native WinUI 3 Dashboard) */
                                    .dash-stack { display: flex; flex-direction: column; gap: 10px; }
                                    .dash-header { display: flex; align-items: center; justify-content: space-between; gap: 12px; margin-bottom: 4px; flex-wrap: wrap; }
                                    .dash-subtitle { font-size: 13px; color: var(--text-secondary); margin-top: 2px; }
                                    .dash-card {
                                        background: var(--bg-card);
                                        border: 1px solid var(--border-card);
                                        border-radius: 4px;
                                        padding: 16px;
                                    }
                                    .dash-card-header { display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap; }
                                    .dash-card-title-row { display: flex; align-items: center; gap: 10px; font-weight: 600; font-size: 14px; color: var(--text-primary); }
                                    .dash-box {
                                        background: rgba(128,128,128,0.08);
                                        border: 1px solid var(--border-card);
                                        border-radius: 4px;
                                        padding: 10px 12px;
                                        font-family: Consolas, monospace;
                                        font-size: 12px;
                                        line-height: 1.5;
                                        color: var(--text-secondary);
                                        word-break: break-word;
                                    }
                                    .dash-link-row {
                                        display: flex;
                                        align-items: center;
                                        justify-content: space-between;
                                        gap: 12px;
                                        flex-wrap: wrap;
                                    }
                                    .dash-link-row + .dash-link-row { margin-top: 8px; padding-top: 8px; border-top: 1px solid var(--border-card); }
                                    .dash-grid-3 {
                                        display: grid;
                                        grid-template-columns: repeat(3, minmax(0, 1fr));
                                        gap: 10px;
                                    }
                                    .dash-diag-grid {
                                        display: grid;
                                        grid-template-columns: repeat(3, minmax(0, 1fr));
                                        gap: 10px;
                                    }
                                    .dash-stat-label { font-size: 11px; font-weight: 600; color: var(--text-secondary); letter-spacing: 0.4px; }
                                    .dash-stat-value-row { display: flex; align-items: center; gap: 8px; margin: 6px 0 4px; font-size: 18px; font-weight: 600; color: var(--text-primary); }
                                    .dash-dot { width: 9px; height: 9px; border-radius: 50%; display: inline-block; flex-shrink: 0; }
                                    .dash-muted { font-size: 11.5px; color: var(--text-secondary); }
                                    .dash-pre { margin: 0; font-family: Consolas, monospace; font-size: 11.5px; white-space: pre-wrap; word-break: break-word; color: var(--text-secondary); line-height: 1.45; }

                                    /* Controls inside cards */
                                    .card-select, .card-input {
                                        min-width: 200px;
                                        max-width: 260px;
                                        margin: 0 !important;
                                        padding: 8px 12px;
                                        font-size: 13px;
                                        background: var(--bg-input);
                                        border: 1px solid var(--border-input);
                                        border-radius: 8px;
                                        color: var(--text-primary);
                                        outline: none;
                                        box-sizing: border-box;
                                        transition: border-color 0.15s, box-shadow 0.15s;
                                    }
                                    .card-select:focus, .card-input:focus {
                                        border-color: var(--accent-green);
                                        box-shadow: 0 0 0 2px var(--accent-green-glow);
                                    }

                                    .card-input[type='time'] {
                                        min-width: 130px;
                                        max-width: 150px;
                                        text-align: center;
                                        font-family: inherit;
                                        font-size: 13px;
                                        font-weight: 500;
                                        cursor: pointer;
                                        padding: 7px 10px;
                                    }
                                    .card-input[type='time']::-webkit-calendar-picker-indicator {
                                        cursor: pointer;
                                        opacity: 0.8;
                                        transition: opacity 0.15s, transform 0.15s;
                                    }
                                    .card-input[type='time']::-webkit-calendar-picker-indicator:hover {
                                        opacity: 1;
                                        transform: scale(1.1);
                                    }

                                    /* Modern WinUI ToggleSwitch */
                                    .switch {
                                        position: relative;
                                        display: inline-block;
                                        width: 44px;
                                        height: 22px;
                                        margin: 0;
                                        cursor: pointer;
                                    }
                                    .switch input {
                                        opacity: 0;
                                        width: 0;
                                        height: 0;
                                    }
                                    .slider {
                                        position: absolute;
                                        cursor: pointer;
                                        top: 0; left: 0; right: 0; bottom: 0;
                                        background-color: var(--bg-input);
                                        border: 1px solid var(--border-sheet);
                                        transition: .2s;
                                        border-radius: 22px;
                                    }
                                    .slider:before {
                                        position: absolute;
                                        content: "";
                                        height: 16px;
                                        width: 16px;
                                        left: 2px;
                                        bottom: 2px;
                                        background-color: var(--text-muted);
                                        transition: .2s;
                                        border-radius: 50%;
                                    }
                                    .switch input:checked + .slider {
                                        background-color: var(--accent-green);
                                        border-color: var(--accent-green);
                                    }
                                    .switch input:checked + .slider:before {
                                        transform: translateX(22px);
                                        background-color: #ffffff;
                                    }

                                    /* SettingsExpander-style subgroups */
                                    .settings-subgroup {
                                        margin-left: 20px;
                                        padding-left: 12px;
                                        border-left: 2px solid var(--border-card);
                                        margin-bottom: 8px;
                                    }
                                    .settings-card.sub-card {
                                        background: rgba(255, 255, 255, 0.02);
                                        padding: 10px 14px;
                                    }

                                    .btn-clear-logs {
                                        background: var(--bg-card);
                                        border: 1px solid var(--border-card);
                                        color: var(--text-primary);
                                        padding: 6px 14px;
                                        border-radius: 16px;
                                        font-size: 12px;
                                        font-weight: 500;
                                        cursor: pointer;
                                        display: inline-flex;
                                        align-items: center;
                                        gap: 6px;
                                        transition: background 0.15s;
                                    }
                                    .btn-clear-logs:hover {
                                        background: var(--bg-card-hover);
                                        border-color: #383838;
                                    }

                                    /* Hero Card About */
                                    .hero-about-card {
                                        background: var(--bg-card);
                                        border: 1px solid var(--border-card);
                                        border-radius: 12px;
                                        padding: 22px;
                                        display: flex;
                                        align-items: center;
                                        gap: 20px;
                                        margin-bottom: 16px;
                                    }
                                    .hero-icon {
                                        width: 64px;
                                        height: 64px;
                                        object-fit: contain;
                                        flex-shrink: 0;
                                    }
                                    .hero-title {
                                        margin: 0 0 4px 0;
                                        font-size: 18px;
                                        font-weight: 700;
                                        color: var(--accent-green-bright);
                                    }
                                    .hero-desc {
                                        margin: 0 0 10px 0;
                                        font-size: 13px;
                                        color: var(--text-secondary);
                                        line-height: 1.5;
                                    }
                                    .hero-author-link {
                                        display: inline-flex;
                                        align-items: center;
                                        gap: 6px;
                                        font-size: 12px;
                                        font-weight: 600;
                                        color: var(--accent-green-bright);
                                        text-decoration: none;
                                    }
                                    .hero-author-link:hover {
                                        text-decoration: underline;
                                    }

                                    /* Fixed Bottom Bar */
                                    .app-bottombar {
                                        background: #0a0a0a;
                                        border-top: 1px solid var(--border-sheet);
                                        padding: 0 28px;
                                        display: flex;
                                        align-items: center;
                                        justify-content: space-between;
                                        gap: 20px;
                                        height: 84px;
                                        flex-shrink: 0;
                                        z-index: 10;
                                    }

                                    .status-indicator {
                                        display: flex;
                                        align-items: center;
                                        gap: 10px;
                                        white-space: nowrap;
                                        font-size: 13px;
                                    }
                                    .status-dot {
                                        width: 10px;
                                        height: 10px;
                                        border-radius: 50%;
                                        display: inline-block;
                                        flex-shrink: 0;
                                    }

                                    .links-area {
                                        flex: 1;
                                        display: flex;
                                        justify-content: center;
                                    }

                                    .links-card {
                                        height: 42px;
                                        display: flex;
                                        flex-direction: column;
                                        justify-content: center;
                                        font-size: 13px;
                                        line-height: 20px;
                                        text-align: left;
                                    }

                                    .links-empty {
                                        text-align: center;
                                        color: var(--text-muted);
                                    }

                                    .link-tag {
                                        color: var(--text-secondary);
                                        font-weight: 600;
                                    }

                                    .rtsp-link {
                                        color: var(--accent-green-bright);
                                        text-decoration: none;
                                        font-weight: 500;
                                    }
                                    .rtsp-link:hover { text-decoration: underline; }

                                    .actions-area {
                                        display: flex;
                                        align-items: center;
                                        gap: 8px;
                                        flex-shrink: 0;
                                    }

                                    button {
                                        font-family: inherit;
                                        border: none;
                                        cursor: pointer;
                                        font-weight: 600;
                                        font-size: 14px;
                                        transition: filter 0.15s, transform 0.1s, background-color 0.15s;
                                    }
                                    button:hover { filter: brightness(1.1); }
                                    button:active { transform: scale(0.98); }

                                    .btn-start {
                                        background: var(--accent-green);
                                        color: #ffffff;
                                        padding: 10px 20px;
                                        border-radius: 20px;
                                        white-space: nowrap;
                                    }

                                    .btn-stop {
                                        background: var(--danger-red);
                                        color: #ffffff;
                                        padding: 10px 20px;
                                        border-radius: 20px;
                                        white-space: nowrap;
                                    }

                                    .btn-copy {
                                        background: var(--bg-card);
                                        border: 1px solid var(--border-card);
                                        color: var(--accent-green-bright);
                                        padding: 10px 14px;
                                        border-radius: 20px;
                                        white-space: nowrap;
                                        font-size: 13px;
                                    }
                                    .btn-copy:hover { background: var(--bg-card-hover); }

                                    .btn-preview {
                                        background: var(--bg-card);
                                        border: 1px solid var(--border-card);
                                        color: var(--text-primary);
                                        padding: 10px 14px;
                                        border-radius: 20px;
                                        white-space: nowrap;
                                        font-size: 13px;
                                    }
                                    .btn-preview:hover { background: var(--bg-card-hover); }

                                    /* Preview Tab Styles */
                                    .preview-player-card {
                                        background: #000000;
                                        border: 1px solid var(--border-card);
                                        border-radius: 12px;
                                        overflow: hidden;
                                        box-shadow: 0 4px 20px rgba(0,0,0,0.4);
                                    }
                                    .preview-player-wrapper {
                                        width: 100%;
                                        height: 520px;
                                        background: #000000;
                                        position: relative;
                                        display: flex;
                                        align-items: center;
                                        justify-content: center;
                                    }
                                    .preview-player-wrapper iframe {
                                        width: 100%;
                                        height: 100%;
                                        border: none;
                                    }
                                    .preview-toolbar {
                                        padding: 12px 18px;
                                        background: var(--bg-card);
                                        border-top: 1px solid var(--border-card);
                                        display: flex;
                                        align-items: center;
                                        justify-content: space-between;
                                    }
                                    .preview-meta {
                                        display: flex;
                                        align-items: center;
                                        gap: 10px;
                                    }
                                    .stream-indicator-live {
                                        width: 8px;
                                        height: 8px;
                                        border-radius: 50%;
                                        background: var(--accent-green);
                                        box-shadow: 0 0 8px var(--accent-green);
                                        display: inline-block;
                                    }
                                    .btn-reload-preview {
                                        background: var(--bg-sheet);
                                        border: 1px solid var(--border-card);
                                        color: var(--text-primary);
                                        padding: 6px 12px;
                                        border-radius: 6px;
                                        font-size: 12px;
                                        font-weight: 500;
                                        cursor: pointer;
                                        transition: background 0.15s;
                                    }
                                    .btn-reload-preview:hover {
                                        background: var(--bg-card-hover);
                                    }
                                    .preview-empty-state {
                                        background: var(--bg-card);
                                        border: 1px dashed var(--border-card);
                                        border-radius: 12px;
                                        padding: 60px 20px;
                                        text-align: center;
                                        display: flex;
                                        flex-direction: column;
                                        align-items: center;
                                        justify-content: center;
                                    }
                                    .preview-empty-icon {
                                        font-size: 48px;
                                        margin-bottom: 12px;
                                        opacity: 0.7;
                                    }
                                    .preview-empty-title {
                                        font-size: 17px;
                                        font-weight: 700;
                                        margin: 0 0 8px 0;
                                        color: var(--text-primary);
                                    }
                                    .preview-empty-desc {
                                        font-size: 13px;
                                        color: var(--text-secondary);
                                        max-width: 440px;
                                        margin: 0 0 20px 0;
                                        line-height: 1.5;
                                    }
                                    .btn-start-stream {
                                        background: var(--accent-green);
                                        color: #ffffff;
                                        font-weight: 700;
                                        font-size: 13px;
                                        border: none;
                                        border-radius: 20px;
                                        padding: 10px 24px;
                                        cursor: pointer;
                                        transition: transform 0.15s, background 0.15s;
                                    }
                                    .btn-start-stream:hover {
                                        background: var(--accent-green-bright);
                                        transform: scale(1.02);
                                    }

                                    .btn-check {
                                        background: var(--bg-card);
                                        border: 1px solid var(--border-card);
                                        color: var(--text-primary);
                                        padding: 10px 18px;
                                        border-radius: 18px;
                                        font-size: 13px;
                                        font-weight: 500;
                                        cursor: pointer;
                                        display: inline-flex;
                                        align-items: center;
                                        gap: 8px;
                                        transition: background 0.15s, border-color 0.15s, transform 0.1s;
                                    }
                                    .btn-check:hover {
                                        background: var(--bg-card-hover);
                                        border-color: #383838;
                                    }
                                    .btn-check:active {
                                        transform: scale(0.98);
                                    }

                                    .btn-update {
                                        background: var(--accent-green);
                                        color: #ffffff;
                                        padding: 10px 18px;
                                        border-radius: 18px;
                                        font-size: 13px;
                                        font-weight: 600;
                                        border: none;
                                        cursor: pointer;
                                        display: inline-flex;
                                        align-items: center;
                                        gap: 8px;
                                        transition: background 0.15s, transform 0.1s;
                                    }
                                    .btn-update:hover {
                                        background: var(--accent-green-bright);
                                    }
                                    .btn-update:active {
                                        transform: scale(0.98);
                                    }

                                    label {
                                        font-size: 13px;
                                        font-weight: 500;
                                        color: var(--text-secondary);
                                        display: block;
                                        margin-bottom: 6px;
                                    }

                                    input[type=text], input[type=password], select {
                                        width: 100%;
                                        padding: 9px 12px;
                                        background: var(--bg-input);
                                        border: 1px solid var(--border-input);
                                        border-radius: 8px;
                                        color: var(--text-primary);
                                        font-family: inherit;
                                        font-size: 13px;
                                        margin-bottom: 14px;
                                        outline: none;
                                        transition: border-color 0.15s, box-shadow 0.15s;
                                    }
                                    input[type=text]:focus, input[type=password]:focus, select:focus {
                                        border-color: var(--accent-green);
                                        box-shadow: 0 0 0 2px var(--accent-green-glow);
                                    }

                                    .checkbox-item {
                                        display: flex;
                                        align-items: center;
                                        gap: 10px;
                                        margin: 10px 0;
                                        cursor: pointer;
                                        font-size: 13px;
                                        color: var(--text-primary);
                                    }

                                    input[type=checkbox] {
                                        accent-color: var(--accent-green);
                                        width: 18px;
                                        height: 18px;
                                        cursor: pointer;
                                    }

                                    .flex {
                                        display: flex;
                                        gap: 14px;
                                    }
                                    .flex > div { flex: 1; }

                                    .save-indicator {
                                        position: fixed;
                                        top: 20px;
                                        right: 20px;
                                        background: #162E1E;
                                        border: 1px solid #22C55E;
                                        color: #22C55E;
                                        padding: 6px 14px;
                                        border-radius: 16px;
                                        font-size: 12px;
                                        font-weight: 600;
                                        box-shadow: 0 4px 12px rgba(0,0,0,0.4);
                                        z-index: 1000;
                                    }

                                    .update-alert {
                                        background: #2b220c;
                                        border: 1px solid #ca8a04;
                                        color: #fde047;
                                        border-radius: 10px;
                                        padding: 12px;
                                        font-size: 13px;
                                        font-weight: 600;
                                        margin-bottom: 14px;
                                        text-align: center;
                                    }
                                    body.theme-light .update-alert {
                                        background: #fefce8;
                                        border-color: #fde047;
                                        color: #a16207;
                                    }

                                    #log-viewer {
                                        box-sizing: border-box;
                                        width: 100%;
                                        height: 380px;
                                        background-color: #0b0f17;
                                        color: #4ade80;
                                        font-family: 'Consolas', 'Courier New', monospace;
                                        font-size: 12px;
                                        line-height: 18px;
                                        border: 1px solid var(--border-card);
                                        border-radius: 8px;
                                        padding: 12px;
                                        resize: none;
                                        outline: none;
                                    }

                                    /* Responsive Adjustments for Mobile */
                                    @media (max-width: 768px) {
                                        html, body {
                                            overflow-y: auto;
                                            height: auto;
                                        }
                                        .app-layout {
                                            height: auto;
                                            min-height: 100vh;
                                            overflow: visible;
                                        }
                                        .app-main {
                                            flex-direction: column;
                                            overflow: visible;
                                        }
                                        .app-sidebar {
                                            width: 100%;
                                            flex-direction: row;
                                            overflow-x: auto;
                                            padding: 8px 10px;
                                            border-right: none;
                                            border-bottom: 1px solid var(--border-sheet);
                                        }
                                        .nav-item {
                                            white-space: nowrap;
                                            border-left: none !important;
                                            border-bottom: 3px solid transparent;
                                            padding: 8px 12px;
                                        }
                                        .nav-item.active {
                                            border-bottom: 3px solid var(--accent-green);
                                        }
                                        .app-content {
                                            padding: 18px 16px;
                                            overflow: visible;
                                        }
                                        .content-container {
                                            max-width: 100%;
                                        }
                                        .app-bottombar {
                                            flex-direction: column;
                                            align-items: stretch;
                                            height: auto;
                                            gap: 12px;
                                            padding: 16px;
                                        }
                                        .actions-area {
                                            justify-content: center;
                                            flex-wrap: wrap;
                                        }
                                        .hero-about-card {
                                            flex-direction: column;
                                            text-align: center;
                                        }
                                        .preview-player-wrapper {
                                            height: 260px;
                                        }
                                        .settings-card {
                                            flex-direction: column;
                                            align-items: flex-start;
                                            gap: 12px;
                                        }
                                        .settings-card-right {
                                            width: 100%;
                                            justify-content: flex-end;
                                        }
                                        .card-select, .card-input {
                                            width: 100%;
                                            max-width: 100%;
                                        }
                                        .settings-subgroup {
                                            margin-left: 8px;
                                            padding-left: 8px;
                                        }
                                        .dash-grid-3, .dash-diag-grid {
                                            grid-template-columns: 1fr;
                                        }
                                    }
";
    }
}
