// TweakDeck
// A small Windows setup tool with two tabs:
//   Tweaks - tick a setting to turn it on, untick it to turn it off.
//   Apps   - tick apps and install them with winget or Chocolatey.
// Tweaks only change the current user's settings, so no admin rights are needed.
// The original value of each setting is saved to tweakdeck_backup.txt
// before it changes, so "Undo all" can put everything back.

#define _CRT_SECURE_NO_WARNINGS
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <commctrl.h>
#include <shellapi.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#ifdef _MSC_VER
#pragma comment(lib, "user32.lib")
#pragma comment(lib, "gdi32.lib")
#pragma comment(lib, "advapi32.lib")
#pragma comment(lib, "shell32.lib")
#pragma comment(lib, "comctl32.lib")
#pragma comment(linker, "/manifestdependency:\"type='win32' name='Microsoft.Windows.Common-Controls' version='6.0.0.0' processorArchitecture='*' publicKeyToken='6595b64144ccf1df' language='*'\"")
#endif

#define APP_TITLE        "TweakDeck"
#define BACKUP_FILE      "tweakdeck_backup.txt"
#define EXPLORER_KEY     "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced"
#define PERSONALIZE_KEY  "Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize"
#define SEARCH_KEY       "Software\\Microsoft\\Windows\\CurrentVersion\\Search"
#define GAMEBAR_KEY      "Software\\Microsoft\\GameBar"

enum {
    ID_TAB_TWEAKS = 101,
    ID_TAB_APPS,
    ID_LIST,
    ID_ACTION,
    ID_UNDO,
    ID_EXTRA,
    ID_RAD_WINGET,
    ID_RAD_CHOCO,
    ID_STATUS
};

enum { MODE_TWEAKS, MODE_APPS };

/* ---------- Data ---------- */

typedef struct {
    const char *name;   // shown in the list
    const char *desc;   // shown next to it
    const char *subkey; // registry folder (under HKEY_CURRENT_USER)
    const char *value;  // registry value name
    DWORD on_value;     // value when the box is ticked
    DWORD off_value;    // value when the box is not ticked
} Tweak;

static const Tweak tweaks[] = {
    { "Show file extensions",       "Show .txt, .exe and other endings in File Explorer",
      EXPLORER_KEY,    "HideFileExt",           0, 1 },
    { "Show hidden files",          "Show files and folders marked as hidden",
      EXPLORER_KEY,    "Hidden",                1, 2 },
    { "Dark mode for apps",         "Apps use the dark theme",
      PERSONALIZE_KEY, "AppsUseLightTheme",     0, 1 },
    { "Dark mode for Windows",      "Taskbar, Start menu and system windows go dark",
      PERSONALIZE_KEY, "SystemUsesLightTheme",  0, 1 },
    { "Transparency effects",       "See-through effects on the taskbar and Start menu",
      PERSONALIZE_KEY, "EnableTransparency",    1, 0 },
    { "Centered taskbar icons",     "Windows 11 style: icons sit in the middle",
      EXPLORER_KEY,    "TaskbarAl",             1, 0 },
    { "Hide taskbar search box",    "Remove the search box from the taskbar",
      SEARCH_KEY,      "SearchboxTaskbarMode",  0, 2 },
    { "Hide Task View button",      "Remove the Task View button from the taskbar",
      EXPLORER_KEY,    "ShowTaskViewButton",    0, 1 },
    { "Game Mode",                  "Let Windows favor the game you are playing",
      GAMEBAR_KEY,     "AutoGameModeEnabled",   1, 0 },
    { "Turn off Bing in Start",     "Start menu search stays on this PC",
      SEARCH_KEY,      "BingSearchEnabled",     0, 1 },
};
#define TWEAK_COUNT ((int)(sizeof tweaks / sizeof tweaks[0]))

typedef struct {
    const char *name;
    const char *winget; // winget package id
    const char *choco;  // Chocolatey package name
} App;

static const App apps[] = {
    { "Brave Browser",            "Brave.Brave",                "brave" },
    { "Google Chrome",            "Google.Chrome",              "googlechrome" },
    { "Firefox",                  "Mozilla.Firefox",            "firefox" },
    { "VS Code",                  "Microsoft.VisualStudioCode", "vscode" },
    { "VSCodium",                 "VSCodium.VSCodium",          "vscodium" },
    { "Git",                      "Git.Git",                    "git" },
    { "7-Zip",                    "7zip.7zip",                  "7zip" },
    { "Notepad++",                "Notepad++.Notepad++",        "notepadplusplus" },
    { "VLC media player",         "VideoLAN.VLC",               "vlc" },
    { "PowerToys",                "Microsoft.PowerToys",        "powertoys" },
    { "Everything (file search)", "voidtools.Everything",       "everything" },
    { "qBittorrent",              "qBittorrent.qBittorrent",    "qbittorrent" },
    { "Discord",                  "Discord.Discord",            "discord" },
    { "Spotify",                  "Spotify.Spotify",            "spotify" },
    { "Steam",                    "Valve.Steam",                "steam" },
};
#define APP_COUNT ((int)(sizeof apps / sizeof apps[0]))

/* ---------- Globals ---------- */

static HINSTANCE g_inst;
static HWND g_hwnd, g_list, g_tab_tweaks, g_tab_apps, g_action, g_undo, g_extra;
static HWND g_rad_winget, g_rad_choco, g_status;
static int g_mode = MODE_TWEAKS;

/* ---------- Small helpers ---------- */

static void set_status(const char *text)
{
    SetWindowTextA(g_status, text);
}

static HWND make_control(HWND parent, const char *cls, const char *text, DWORD style, int id)
{
    return CreateWindowExA(0, cls, text, WS_CHILD | WS_VISIBLE | style,
                           0, 0, 0, 0, parent, (HMENU)(INT_PTR)id, g_inst, NULL);
}

static void set_column_titles(const char *first, const char *second)
{
    LVCOLUMNA col;
    memset(&col, 0, sizeof col);
    col.mask = LVCF_TEXT;
    col.pszText = (LPSTR)first;
    ListView_SetColumn(g_list, 0, &col);
    col.pszText = (LPSTR)second;
    ListView_SetColumn(g_list, 1, &col);
}

/* ---------- Registry ---------- */

static int read_dword(const Tweak *t, DWORD *out)
{
    DWORD size = sizeof(DWORD);
    LONG rc = RegGetValueA(HKEY_CURRENT_USER, t->subkey, t->value,
                           RRF_RT_REG_DWORD, NULL, out, &size);
    return rc == ERROR_SUCCESS;
}

static int write_dword(const Tweak *t, DWORD value)
{
    LONG rc = RegSetKeyValueA(HKEY_CURRENT_USER, t->subkey, t->value,
                              REG_DWORD, &value, sizeof(DWORD));
    return rc == ERROR_SUCCESS;
}

static void delete_value(const Tweak *t)
{
    RegDeleteKeyValueA(HKEY_CURRENT_USER, t->subkey, t->value);
}

// 1 if the setting currently has its "ticked" value.
static int tweak_is_on(const Tweak *t)
{
    DWORD v = 0;
    return read_dword(t, &v) && v == t->on_value;
}

/* ---------- Backup ---------- */

// 1 if this tweak already has a line in the backup file.
static int backup_has(int index)
{
    FILE *f = fopen(BACKUP_FILE, "r");
    if (!f) return 0;

    int i = 0;
    char word[32];
    int found = 0;
    while (fscanf(f, "%d %31s", &i, word) == 2) {
        if (i == index) { found = 1; break; }
    }
    fclose(f);
    return found;
}

// Saves the original value, but only the first time a tweak is changed.
static int save_backup(int index, const Tweak *t)
{
    if (backup_has(index)) return 1;

    FILE *f = fopen(BACKUP_FILE, "a");
    if (!f) return 0;

    DWORD original = 0;
    if (read_dword(t, &original))
        fprintf(f, "%d %lu\n", index, (unsigned long)original);
    else
        fprintf(f, "%d missing\n", index);

    fclose(f);
    return 1;
}

/* ---------- Lists ---------- */

static void fill_tweaks(void)
{
    ListView_DeleteAllItems(g_list);
    for (int i = 0; i < TWEAK_COUNT; i++) {
        LVITEMA item;
        memset(&item, 0, sizeof item);
        item.mask = LVIF_TEXT;
        item.iItem = i;
        item.pszText = (LPSTR)tweaks[i].name;
        ListView_InsertItem(g_list, &item);
        ListView_SetItemText(g_list, i, 1, (LPSTR)tweaks[i].desc);
        ListView_SetCheckState(g_list, i, tweak_is_on(&tweaks[i]));
    }
}

static void fill_apps(void)
{
    char detail[200];
    ListView_DeleteAllItems(g_list);
    for (int i = 0; i < APP_COUNT; i++) {
        LVITEMA item;
        memset(&item, 0, sizeof item);
        item.mask = LVIF_TEXT;
        item.iItem = i;
        item.pszText = (LPSTR)apps[i].name;
        ListView_InsertItem(g_list, &item);
        snprintf(detail, sizeof detail, "%s  /  %s", apps[i].winget, apps[i].choco);
        ListView_SetItemText(g_list, i, 1, detail);
    }
}

/* ---------- Actions ---------- */

// Makes each setting match its box. Only settings that actually change are backed up.
static void apply_tweaks(void)
{
    int changed = 0;
    for (int i = 0; i < TWEAK_COUNT; i++) {
        const Tweak *t = &tweaks[i];
        int want_on = ListView_GetCheckState(g_list, i) ? 1 : 0;
        if (want_on == tweak_is_on(t)) continue;

        if (!save_backup(i, t)) {
            set_status("Could not write the backup file. Nothing else was changed.");
            return;
        }
        if (write_dword(t, want_on ? t->on_value : t->off_value))
            changed++;
    }

    if (changed == 0)
        set_status("Nothing to change. The settings already match the boxes.");
    else
        set_status("Changes applied. Click Restart Explorer to see them.");
}

// Puts every changed setting back to its saved original value.
static void undo_all(void)
{
    FILE *f = fopen(BACKUP_FILE, "r");
    if (!f) {
        set_status("Nothing to undo.");
        return;
    }

    int index = 0;
    char word[32];
    while (fscanf(f, "%d %31s", &index, word) == 2) {
        if (index < 0 || index >= TWEAK_COUNT) continue;

        if (strcmp(word, "missing") == 0)
            delete_value(&tweaks[index]);
        else
            write_dword(&tweaks[index], (DWORD)strtoul(word, NULL, 10));
    }
    fclose(f);
    remove(BACKUP_FILE);

    fill_tweaks();
    set_status("Everything is back to how it was. Click Restart Explorer to see it.");
}

static void restart_explorer(void)
{
    SHELLEXECUTEINFOA sei;
    memset(&sei, 0, sizeof sei);
    sei.cbSize = sizeof sei;
    sei.fMask = SEE_MASK_NOCLOSEPROCESS;
    sei.lpFile = "taskkill.exe";
    sei.lpParameters = "/f /im explorer.exe";
    sei.nShow = SW_HIDE;
    if (ShellExecuteExA(&sei) && sei.hProcess) {
        WaitForSingleObject(sei.hProcess, 5000);
        CloseHandle(sei.hProcess);
    }
    ShellExecuteA(g_hwnd, "open", "explorer.exe", NULL, NULL, SW_SHOWNORMAL);
    set_status("Explorer restarted.");
}

// Writes a small batch file with the install commands for the ticked apps,
// then opens it in a new window so the user can see each install.
static void install_apps(void)
{
    int use_choco = (SendMessage(g_rad_choco, BM_GETCHECK, 0, 0) == BST_CHECKED);

    int picked = 0;
    for (int i = 0; i < APP_COUNT; i++)
        if (ListView_GetCheckState(g_list, i)) picked++;
    if (picked == 0) {
        set_status("Tick at least one app first.");
        return;
    }

    char tmp[MAX_PATH];
    char path[MAX_PATH];
    GetTempPathA(MAX_PATH, tmp);
    snprintf(path, sizeof path, "%stweakdeck_install.bat", tmp);

    FILE *f = fopen(path, "w");
    if (!f) {
        set_status("Could not create the install script.");
        return;
    }

    fprintf(f, "@echo off\n");
    fprintf(f, "title TweakDeck - installing apps\n");
    if (use_choco) {
        fprintf(f, "where choco >nul 2>&1\n");
        fprintf(f, "if errorlevel 1 (\n");
        fprintf(f, "  echo Chocolatey is not installed. Get it from https://chocolatey.org/install\n");
        fprintf(f, "  pause\n");
        fprintf(f, "  exit /b 1\n");
        fprintf(f, ")\n");
    }
    for (int i = 0; i < APP_COUNT; i++) {
        if (!ListView_GetCheckState(g_list, i)) continue;
        if (use_choco)
            fprintf(f, "choco install %s -y\n", apps[i].choco);
        else
            fprintf(f, "winget install --id %s -e --accept-package-agreements --accept-source-agreements\n",
                    apps[i].winget);
    }
    fprintf(f, "echo.\n");
    fprintf(f, "echo Finished.\n");
    fprintf(f, "pause\n");
    fclose(f);

    // Chocolatey needs admin rights, so it is started with "runas" (Windows asks first).
    HINSTANCE r = ShellExecuteA(g_hwnd, use_choco ? "runas" : "open", path,
                                NULL, NULL, SW_SHOWNORMAL);
    if ((INT_PTR)r <= 32) {
        set_status("Could not start the installer.");
        return;
    }
    set_status("Installer opened in a new window. Follow its prompts.");
}

/* ---------- Window layout ---------- */

static void show_mode(int mode)
{
    g_mode = mode;
    int tweaks_mode = (mode == MODE_TWEAKS);

    ShowWindow(g_undo, tweaks_mode ? SW_SHOW : SW_HIDE);
    ShowWindow(g_extra, tweaks_mode ? SW_SHOW : SW_HIDE);
    ShowWindow(g_rad_winget, tweaks_mode ? SW_HIDE : SW_SHOW);
    ShowWindow(g_rad_choco, tweaks_mode ? SW_HIDE : SW_SHOW);

    SetWindowTextA(g_action, tweaks_mode ? "Apply" : "Install checked");
    EnableWindow(g_tab_tweaks, !tweaks_mode);   // the current tab is greyed out
    EnableWindow(g_tab_apps, tweaks_mode);

    if (tweaks_mode) {
        set_column_titles("Tweak", "What it does");
        fill_tweaks();
        set_status("Tick what you want on, then click Apply.");
    } else {
        set_column_titles("App", "Winget ID  /  Chocolatey name");
        fill_apps();
        set_status("Tick the apps you want, then click Install checked.");
    }
}

static BOOL CALLBACK set_font_cb(HWND child, LPARAM font)
{
    SendMessage(child, WM_SETFONT, (WPARAM)font, TRUE);
    return TRUE;
}

static void create_controls(HWND hwnd)
{
    g_hwnd = hwnd;

    g_tab_tweaks = make_control(hwnd, "BUTTON", "Tweaks", BS_PUSHBUTTON, ID_TAB_TWEAKS);
    g_tab_apps   = make_control(hwnd, "BUTTON", "Apps", BS_PUSHBUTTON, ID_TAB_APPS);

    g_list = CreateWindowExA(WS_EX_CLIENTEDGE, WC_LISTVIEWA, "",
                             WS_CHILD | WS_VISIBLE | WS_BORDER | LVS_REPORT | LVS_SHOWSELALWAYS,
                             0, 0, 0, 0, hwnd, (HMENU)(INT_PTR)ID_LIST, g_inst, NULL);
    ListView_SetExtendedListViewStyle(g_list,
        LVS_EX_CHECKBOXES | LVS_EX_FULLROWSELECT | LVS_EX_DOUBLEBUFFER);

    LVCOLUMNA col;
    memset(&col, 0, sizeof col);
    col.mask = LVCF_TEXT | LVCF_WIDTH;
    col.cx = 220;
    col.pszText = "Tweak";
    ListView_InsertColumn(g_list, 0, &col);
    col.cx = 420;
    col.pszText = "What it does";
    ListView_InsertColumn(g_list, 1, &col);

    g_action     = make_control(hwnd, "BUTTON", "Apply", BS_PUSHBUTTON, ID_ACTION);
    g_undo       = make_control(hwnd, "BUTTON", "Undo all", BS_PUSHBUTTON, ID_UNDO);
    g_extra      = make_control(hwnd, "BUTTON", "Restart Explorer", BS_PUSHBUTTON, ID_EXTRA);
    g_rad_winget = make_control(hwnd, "BUTTON", "Winget", BS_AUTORADIOBUTTON | WS_GROUP, ID_RAD_WINGET);
    g_rad_choco  = make_control(hwnd, "BUTTON", "Chocolatey", BS_AUTORADIOBUTTON, ID_RAD_CHOCO);
    g_status     = make_control(hwnd, "STATIC", "", SS_LEFT, ID_STATUS);

    SendMessage(g_rad_winget, BM_SETCHECK, BST_CHECKED, 0);

    EnumChildWindows(hwnd, set_font_cb, (LPARAM)GetStockObject(DEFAULT_GUI_FONT));

    show_mode(MODE_TWEAKS);
}

static void layout(HWND hwnd)
{
    if (!g_list) return;

    RECT rc;
    GetClientRect(hwnd, &rc);
    int w = rc.right;
    int h = rc.bottom;
    const int pad = 12;

    MoveWindow(g_tab_tweaks, pad, pad, 110, 30, TRUE);
    MoveWindow(g_tab_apps, pad + 118, pad, 110, 30, TRUE);

    int list_top = pad + 30 + pad;
    int btn_y = h - 66;
    int list_h = (btn_y - pad) - list_top;
    if (list_h < 50) list_h = 50;
    MoveWindow(g_list, pad, list_top, w - 2 * pad, list_h, TRUE);

    int col1 = w - 2 * pad - 220 - 24;
    if (col1 < 100) col1 = 100;
    ListView_SetColumnWidth(g_list, 1, col1);

    MoveWindow(g_action, pad, btn_y, 150, 30, TRUE);
    MoveWindow(g_undo, pad + 160, btn_y, 130, 30, TRUE);
    MoveWindow(g_extra, pad + 300, btn_y, 150, 30, TRUE);
    MoveWindow(g_rad_winget, pad + 160, btn_y + 6, 100, 24, TRUE);
    MoveWindow(g_rad_choco, pad + 270, btn_y + 6, 120, 24, TRUE);
    MoveWindow(g_status, pad, h - 26, w - 2 * pad, 20, TRUE);
}

/* ---------- Window procedure ---------- */

static LRESULT CALLBACK wnd_proc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp)
{
    switch (msg) {
    case WM_CREATE:
        create_controls(hwnd);
        return 0;

    case WM_SIZE:
        layout(hwnd);
        return 0;

    case WM_COMMAND:
        switch (LOWORD(wp)) {
        case ID_TAB_TWEAKS: show_mode(MODE_TWEAKS); break;
        case ID_TAB_APPS:   show_mode(MODE_APPS); break;
        case ID_ACTION:
            if (g_mode == MODE_TWEAKS) apply_tweaks();
            else install_apps();
            break;
        case ID_UNDO:  undo_all(); break;
        case ID_EXTRA: restart_explorer(); break;
        }
        return 0;

    case WM_DESTROY:
        PostQuitMessage(0);
        return 0;
    }
    return DefWindowProcA(hwnd, msg, wp, lp);
}

/* ---------- Entry point ---------- */

int WINAPI WinMain(HINSTANCE hInst, HINSTANCE hPrev, LPSTR cmdLine, int showCmd)
{
    (void)hPrev;
    (void)cmdLine;
    g_inst = hInst;

    INITCOMMONCONTROLSEX icc;
    icc.dwSize = sizeof icc;
    icc.dwICC = ICC_LISTVIEW_CLASSES;
    InitCommonControlsEx(&icc);

    WNDCLASSA wc;
    memset(&wc, 0, sizeof wc);
    wc.lpfnWndProc = wnd_proc;
    wc.hInstance = hInst;
    wc.lpszClassName = "TweakDeckWindow";
    wc.hCursor = LoadCursor(NULL, IDC_ARROW);
    wc.hbrBackground = (HBRUSH)(COLOR_WINDOW + 1);
    RegisterClassA(&wc);

    HWND hwnd = CreateWindowExA(0, "TweakDeckWindow", APP_TITLE, WS_OVERLAPPEDWINDOW,
                                CW_USEDEFAULT, CW_USEDEFAULT, 760, 560,
                                NULL, NULL, hInst, NULL);
    if (!hwnd) return 1;

    ShowWindow(hwnd, showCmd);
    UpdateWindow(hwnd);

    MSG msg;
    while (GetMessageA(&msg, NULL, 0, 0) > 0) {
        TranslateMessage(&msg);
        DispatchMessageA(&msg);
    }
    return (int)msg.wParam;
}
