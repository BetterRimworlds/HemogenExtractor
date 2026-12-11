#!/bin/bash
# ==== build.sh ====
# Check if inotifywait is installed
if [ -z "$(which inotifywait)" ]; then
    echo "inotifywait not installed."
    echo "Install the inotify-tools package and try again."
    exit 1
fi

# Directory to monitor for changes
dir="./Source"
MOD=$(basename $PWD)
if [[ ! -f "Source/${MOD}.sln" ]]; then
    MOD=$(basename "$(ls Source/*.sln | head -n1)" .sln)
fi

# Define the path to your solution file
solutionPath="Source/${MOD}.sln"

# Primary RimWorld install (staging directory for this mod's builds)
PRIMARY_RIMWORLD="/rimworld/1.7-steam"


function sync_mod() {
    if [ -d "${MOD}/Languages/Spanish" ]; then
        rm -rf "${MOD}/Languages/SpanishLatin"
        cp -avf "${MOD}/Languages/Spanish" "${MOD}/Languages/SpanishLatin"
    fi

    # Copy over the mod directory.
    rsync -a "${MOD}" "${PRIMARY_RIMWORLD}/Mods/"

    # Copy over and reformat the README.
    if [[ -f README.md ]]; then
        cp README.md "${PRIMARY_RIMWORLD}/Mods/${MOD}"
        if command -v unix2dos >/dev/null 2>&1; then
            unix2dos "${PRIMARY_RIMWORLD}/Mods/${MOD}/README.md"
        fi
    fi

}

function build() {
    rm -rf "${PRIMARY_RIMWORLD}/Mods/${MOD}"

    echo "Building for configuration: v1.7"
    dotnet build "$solutionPath" --configuration "Release v1.7" || {
        echo "Build failed for v1.7. Aborting sync."
        return 1
    }

    sync_mod
    echo "All builds completed!"
}

build || exit 1

if [ "$1" == "1" ]; then
    echo "Done"
    exit
fi

## Watch for changes to .cs and XML files in the directory and subdirectories
#inotifywait --recursive --monitor --format "%e %w%f" \
#    --exclude '/\.idea($|/)' \
#    --event modify,move,create,delete "$dir" "$MOD" |
#    while read event fullpath; do
#        if [[ "$fullpath" == "$dir"* && "$fullpath" == *.cs ]]; then
#            echo "Running build for $fullpath"
#            build || echo "Build failed, skipping sync."
#        elif [[ "$fullpath" == "$MOD"* && "$fullpath" == *.xml ]]; then
#            echo "Running sync_mod for $fullpath"
#            sync_mod
#        fi
#    done
