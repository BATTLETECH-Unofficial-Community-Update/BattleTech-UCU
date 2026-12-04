// The main executable of "BattleTech UCU Setup.app" (../app.sh), and of its copy in an install, "BattleTech UCU
// Launcher.app" (MacLauncher.PlaceBundle): runs the ucu tool beside it, which, started with no arguments from a bundle,
// opens the launcher window (MacMain.cs). A stub because signing a bundle re-signs its main executable: ucu stays nested
// code, byte for byte the signed ucu-macos-<cpu> the release publishes, so the tool finds its own release's app and the
// launcher's own update by that digest.
#include <limits.h>
#include <mach-o/dyld.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>

int main(int argc, char **argv) {
    (void)argc;
    char raw[PATH_MAX], self[PATH_MAX];
    uint32_t size = sizeof raw;
    if (_NSGetExecutablePath(raw, &size) != 0 || !realpath(raw, self)) {
        fprintf(stderr, "setup: this app's own path couldn't be read\n");
        return 1;
    }
    char *slash = strrchr(self, '/');
    if (!slash || (size_t)(slash - self) + sizeof "/ucu" > sizeof self) {
        fprintf(stderr, "setup: this app's path is too long\n");
        return 1;
    }
    memcpy(slash, "/ucu", sizeof "/ucu");
    argv[0] = self;
    execv(self, argv);
    perror(self);
    return 1;
}
