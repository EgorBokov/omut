#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
project="$PWD"
version=$(awk '/^m_EditorVersion:/{print $2;exit}' ProjectSettings/ProjectVersion.txt)
unity="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
if [[ ! -x "$unity" ]]; then
    echo "Unity $version не найдена по пути $unity" >&2
    echo "Задайте UNITY_EDITOR, указав путь к Unity.app/Contents/MacOS/Unity." >&2
    exit 1
fi
mkdir -p Builds
build_omut(){
    local platform="$1" method="$2" player="$3" log="$project/Builds/$2.log"
    echo "ОМУТ · $platform · $log"
    : > "$log"
    if ! "$unity" -batchmode -quit -nographics -projectPath "$project" -buildTarget "$platform" \
        -executeMethod "OmutBuild.$method" -logFile "$log" ||
        ! grep -q 'OMUT BUILT' "$log" || [[ ! -f "$player" ]]; then
        tail -n 50 "$log" >&2
        echo "Ошибка сборки. Журнал $log" >&2
        exit 1
    fi
    echo "Готово  $project/$player"
}
case "${1:-mac}" in
    mac) build_omut OSXUniversal Mac Builds/macOS/Omut.app/Contents/MacOS/Omut ;;
    win) build_omut Win64 Windows Builds/Windows/Omut.exe ;;
    *) echo 'Build.command [mac|win]' >&2; exit 2 ;;
esac
