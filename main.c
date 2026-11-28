// XtremeShell Lite - a small Windows tweak tool written in C.
//
// It changes settings for YOUR user account only (HKEY_CURRENT_USER),
// so it does not need administrator rights.
// Before a setting is changed, its original value is saved to a backup file,
// so "U" in the menu can put everything back the way it was.

#define _CRT_SECURE_NO_WARNINGS   // stops Visual Studio from complaining about fopen/fscanf
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#ifdef _MSC_VER
#pragma comment(lib, "advapi32.lib")   // registry functions live in advapi32
#endif

#define BACKUP_FILE    "xtreme_backup.txt"
#define EXPLORER_KEY   "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced"
#define PERSONALIZE_KEY "Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize"

// One tweak = one registry value that we can switch on and off.
typedef struct {
    const char *name;     // text shown in the menu
    const char *subkey;   // the registry folder
    const char *value;    // the value name inside that folder
    DWORD on_value;       // value that means "tweak is applied"
    DWORD off_value;      // value that means "tweak is not applied"
} Tweak;

// The list of tweaks. To add one, copy a line and change it.
static const Tweak tweaks[] = {
    { "Show file extensions", EXPLORER_KEY,    "HideFileExt",      0, 1 },
    { "Show hidden files",    EXPLORER_KEY,    "Hidden",           1, 2 },
    { "Dark mode for apps",   PERSONALIZE_KEY, "AppsUseLightTheme", 0, 1 },
};
#define TWEAK_COUNT ((int)(sizeof tweaks / sizeof tweaks[0]))

// ---------- Registry helpers ----------

// Reads a DWORD value. Returns 1 if it exists, 0 if not.
static int read_dword(const Tweak *t, DWORD *out)
{
    DWORD size = sizeof(DWORD);
    LONG rc = RegGetValueA(HKEY_CURRENT_USER, t->subkey, t->value,
                           RRF_RT_REG_DWORD, NULL, out, &size);
    return rc == ERROR_SUCCESS;
}

// Writes a DWORD value, creating the folder/value if needed.
static int write_dword(const Tweak *t, DWORD value)
{
    LONG rc = RegSetKeyValueA(HKEY_CURRENT_USER, t->subkey, t->value,
                              REG_DWORD, &value, sizeof(DWORD));
    return rc == ERROR_SUCCESS;
}

// Deletes a value, so Windows goes back to its default.
static int delete_value(const Tweak *t)
{
    LONG rc = RegDeleteKeyValueA(HKEY_CURRENT_USER, t->subkey, t->value);
    return rc == ERROR_SUCCESS || rc == ERROR_FILE_NOT_FOUND;
}

// ---------- Backup helpers ----------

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

// Saves the ORIGINAL value of a tweak (only the first time we touch it).
// Returns 1 on success, 0 if the backup file could not be written.
static int save_backup(int index, const Tweak *t)
{
    if (backup_exists(index)) return 1;   // we already have the original

    FILE *f = fopen(BACKUP_FILE, "a");
    if (!f) return 0;

    DWORD original = 0;
    if (read_dword(t, &original))
        fprintf(f, "%d %lu\n", index, (unsigned long)original);
    else
        fprintf(f, "%d missing\n", index);   // the value did not exist before

    fclose(f);
    return 1;
}

// ---------- Features ----------

// Shows every tweak with ON or OFF next to it.
static void show_status(void)
{
    printf("\n  Current settings:\n");
    for (int i = 0; i < TWEAK_COUNT; i++) {
        DWORD v = 0;
        int applied = read_dword(&tweaks[i], &v) && v == tweaks[i].on_value;
        printf("  %d. %-24s [%s]\n", i + 1, tweaks[i].name, applied ? "ON " : "OFF");
    }
}

// Switches one tweak on if it is off, or off if it is on.
static void toggle_tweak(int index)
{
    const Tweak *t = &tweaks[index];

    DWORD current = 0;
    int applied = read_dword(t, &current) && current == t->on_value;

    // Save the original value BEFORE changing anything.
    if (!save_backup(index, t)) {
        printf("Could not write the backup file, so nothing was changed.\n");
        return;
    }

    DWORD new_value = applied ? t->off_value : t->on_value;
    if (write_dword(t, new_value)) {
        printf("%s is now %s.\n", t->name, applied ? "OFF" : "ON");
        printf("Press R to restart Explorer if you don't see it change yet.\n");
    } else {
        printf("Could not change \"%s\".\n", t->name);
    }
}

// Puts every changed setting back to its saved original value.
static void restore_all(void)
{
    FILE *f = fopen(BACKUP_FILE, "r");
    if (!f) {
        printf("Nothing to undo. No backup file was found.\n");
        return;
    }

    int index = 0;
    char word[32];
    while (fscanf(f, "%d %31s", &index, word) == 2) {
        if (index < 0 || index >= TWEAK_COUNT) continue;

        const Tweak *t = &tweaks[index];
        if (strcmp(word, "missing") == 0)
            delete_value(t);                                  // did not exist before
        else
            write_dword(t, (DWORD)strtoul(word, NULL, 10));   // restore the number

        printf("Restored: %s\n", t->name);
    }
    fclose(f);
    remove(BACKUP_FILE);
    printf("All changes have been undone.\n");
}

// Restarts Explorer (the taskbar and file window) so changes show up.
static void restart_explorer(void)
{
    printf("Restarting Explorer. The taskbar may flicker for a moment.\n");
    system("taskkill /f /im explorer.exe >nul 2>&1");
    system("start explorer.exe");
}

// ---------- Main menu ----------

int main(void)
{
    char line[64];

    SetConsoleTitleA("XtremeShell Lite");

    for (;;) {
        printf("\n==============================\n");
        printf("   XtremeShell Lite (C)\n");
        printf("==============================\n");
        show_status();
        printf("\n  Type a number to switch a setting.\n");
        printf("  R = restart Explorer   U = undo all changes   0 = exit\n");
        printf("\n> ");

        if (!fgets(line, sizeof line, stdin)) break;   // stop if input is closed

        char c = line[0];
        if (c == '0') {
            break;
        } else if (c >= '1' && c <= '0' + TWEAK_COUNT) {
            toggle_tweak(c - '1');                       // '1' -> index 0, and so on
        } else if (c == 'r' || c == 'R') {
            restart_explorer();
        } else if (c == 'u' || c == 'U') {
            restore_all();
        } else {
            printf("Unknown choice. Try again.\n");
        }
    }

    printf("Bye!\n");
    return 0;
}
