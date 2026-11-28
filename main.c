// TweakDeck
// Switch a few Windows settings on and off from a console menu.
// Only the current user's settings change, so no admin rights are needed.
// The original value is saved to tweakdeck_backup.txt before each change,
// so the U option can put everything back.

#define _CRT_SECURE_NO_WARNINGS
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#ifdef _MSC_VER
#pragma comment(lib, "advapi32.lib")
#endif

#define BACKUP_FILE     "tweakdeck_backup.txt"
#define EXPLORER_KEY    "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced"
#define PERSONALIZE_KEY "Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize"

typedef struct {
    const char *name;     // text shown in the menu
    const char *subkey;   // registry folder
    const char *value;    // value name inside that folder
    DWORD on_value;       // value when the tweak is applied
    DWORD off_value;      // value when the tweak is not applied
} Tweak;

static const Tweak tweaks[] = {
    { "Show file extensions", EXPLORER_KEY,    "HideFileExt",       0, 1 },
    { "Show hidden files",    EXPLORER_KEY,    "Hidden",            1, 2 },
    { "Dark mode for apps",   PERSONALIZE_KEY, "AppsUseLightTheme", 0, 1 },
};
#define TWEAK_COUNT ((int)(sizeof tweaks / sizeof tweaks[0]))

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

static int delete_value(const Tweak *t)
{
    LONG rc = RegDeleteKeyValueA(HKEY_CURRENT_USER, t->subkey, t->value);
    return rc == ERROR_SUCCESS || rc == ERROR_FILE_NOT_FOUND;
}

/* ---------- Backup ---------- */

// Returns 1 if this tweak already has a line in the backup file.
static int backup_exists(int index)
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

// Saves the original value, but only the first time a tweak is touched.
static int save_backup(int index, const Tweak *t)
{
    if (backup_exists(index)) return 1;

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

/* ---------- Actions ---------- */

static void show_status(void)
{
    printf("\n  Settings:\n");
    for (int i = 0; i < TWEAK_COUNT; i++) {
        DWORD v = 0;
        int applied = read_dword(&tweaks[i], &v) && v == tweaks[i].on_value;
        printf("  %d. %-24s [%s]\n", i + 1, tweaks[i].name, applied ? "ON " : "OFF");
    }
}

static void toggle_tweak(int index)
{
    const Tweak *t = &tweaks[index];

    DWORD current = 0;
    int applied = read_dword(t, &current) && current == t->on_value;

    if (!save_backup(index, t)) {
        printf("Could not write the backup file. Nothing was changed.\n");
        return;
    }

    DWORD new_value = applied ? t->off_value : t->on_value;
    if (write_dword(t, new_value)) {
        printf("%s is now %s.\n", t->name, applied ? "OFF" : "ON");
        printf("Press R to restart Explorer if it doesn't show yet.\n");
    } else {
        printf("Could not change \"%s\".\n", t->name);
    }
}

static void restore_all(void)
{
    FILE *f = fopen(BACKUP_FILE, "r");
    if (!f) {
        printf("Nothing to undo. No backup file found.\n");
        return;
    }

    int index = 0;
    char word[32];
    while (fscanf(f, "%d %31s", &index, word) == 2) {
        if (index < 0 || index >= TWEAK_COUNT) continue;

        const Tweak *t = &tweaks[index];
        if (strcmp(word, "missing") == 0)
            delete_value(t);
        else
            write_dword(t, (DWORD)strtoul(word, NULL, 10));

        printf("Restored: %s\n", t->name);
    }
    fclose(f);
    remove(BACKUP_FILE);
    printf("All changes undone.\n");
}

static void restart_explorer(void)
{
    printf("Restarting Explorer. The taskbar will flicker for a moment.\n");
    system("taskkill /f /im explorer.exe >nul 2>&1");
    system("start explorer.exe");
}

/* ---------- Menu ---------- */

int main(void)
{
    char line[64];

    SetConsoleTitleA("TweakDeck");

    for (;;) {
        printf("\n==============================\n");
        printf("  TweakDeck\n");
        printf("==============================\n");
        show_status();
        printf("\n  Number = flip a setting\n");
        printf("  R = restart Explorer   U = undo all   0 = exit\n");
        printf("\n> ");

        if (!fgets(line, sizeof line, stdin)) break;

        char c = line[0];
        if (c == '0') {
            break;
        } else if (c >= '1' && c <= '0' + TWEAK_COUNT) {
            toggle_tweak(c - '1');
        } else if (c == 'r' || c == 'R') {
            restart_explorer();
        } else if (c == 'u' || c == 'U') {
            restore_all();
        } else {
            printf("Unknown choice.\n");
        }
    }

    return 0;
}
