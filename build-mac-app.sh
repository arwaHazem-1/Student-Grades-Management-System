#!/usr/bin/env bash
# Packages the app as a double-clickable macOS bundle: dist/StudentGrades.app
set -euo pipefail
cd "$(dirname "$0")"
RID="osx-$(uname -m | sed 's/x86_64/x64/')"
APP="dist/StudentGrades.app"
rm -rf "$APP"
# (no -o: MSBuild rejects output paths that contain a comma)
dotnet publish src/StudentGrades -c Release -r "$RID" --self-contained true
mkdir -p "$APP/Contents/MacOS"
cp -R "src/StudentGrades/bin/Release/net8.0/$RID/publish/." "$APP/Contents/MacOS/"
cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>CFBundleName</key><string>StudentGrades</string>
  <key>CFBundleDisplayName</key><string>Student Grades</string>
  <key>CFBundleIdentifier</key><string>edu.fsharp.studentgrades</string>
  <key>CFBundleExecutable</key><string>StudentGrades</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleVersion</key><string>1.0</string>
  <key>CFBundleShortVersionString</key><string>1.0</string>
  <key>NSHighResolutionCapable</key><true/>
</dict></plist>
PLIST
echo "Built $APP"
