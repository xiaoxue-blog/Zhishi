#!/bin/bash
set -e

# ── 从 app.json 读取配置 ──────────────────────────────
CONFIG="app.json"
if [ ! -f "$CONFIG" ]; then
  echo "❌ 找不到 $CONFIG"
  exit 1
fi

read_json() { python3 -c "import json; print(json.load(open('$CONFIG'))['$1'])"; }

APP_DISPLAY_NAME=$(read_json "appName")
APP_NAME_EN=$(read_json "appNameEn")
EXECUTABLE_NAME=$(read_json "executableName")
BUNDLE_ID=$(read_json "bundleId")
VERSION=$(read_json "version")
RID=$(read_json "rid")
PROJECT=$(read_json "projectPath")
LOGO=$(read_json "logoAsset")
MIN_MACOS=$(read_json "minMacOSVersion")

# ── 环境 ──────────────────────────────────────────────
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_ROOT="$HOME/.dotnet"
cd "$(dirname "$0")"

echo "🔨 开始打包「${APP_DISPLAY_NAME}」v${VERSION}..."
echo ""

# ── 1. dotnet publish ─────────────────────────────────
echo "▸ 编译发布 (Release, ${RID})..."
rm -rf "${PUBLISH_DIR:-publish}/${RID}"
dotnet publish "$PROJECT" \
  -c Release \
  -r "$RID" \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:Version="$VERSION" \
  -p:AssemblyVersion="$VERSION" \
  -p:InformationalVersion="$VERSION" \
  -p:Product="${APP_DISPLAY_NAME}" \
  -p:Company="${APP_DISPLAY_NAME}" \
  -p:Copyright="$(read_json "copyright")" \
  -o publish/"${RID}" \
  -v quiet

echo "  ✅ 编译完成"

# ── 2. 生成 .icns 图标 ────────────────────────────────
echo "▸ 生成图标..."

# Check if user has a custom icon selected in settings
ICON_SOURCE="$LOGO"
SETTINGS_FILE="$HOME/Library/Application Support/Zhishi/settings.json"
APP_DATA_DIR="$HOME/Library/Application Support/Zhishi"
if [ -f "$SETTINGS_FILE" ]; then
  ICON_INDEX=$(python3 -c "import json; print(json.load(open('$SETTINGS_FILE')).get('AppIconIndex', 0))" 2>/dev/null || echo "0")
  if [ "$ICON_INDEX" -ge 2 ] 2>/dev/null; then
    SLOT=$((ICON_INDEX - 2))
    CUSTOM_ICON="$APP_DATA_DIR/custom_icon_${SLOT}.png"
    if [ -f "$CUSTOM_ICON" ]; then
      ICON_SOURCE="$CUSTOM_ICON"
      echo "  📌 使用自定义图标: custom_icon_${SLOT}.png"
    fi
  fi
fi

ICONSET="/tmp/${EXECUTABLE_NAME}.iconset"
rm -rf "$ICONSET"
mkdir -p "$ICONSET"

for size in 16 32 64 128 256 512 1024; do
  sips -z $size $size "$ICON_SOURCE" --out "$ICONSET/icon_${size}x${size}.png" >/dev/null 2>&1
done
cp "$ICONSET/icon_32x32.png"   "$ICONSET/icon_16x16@2x.png"
cp "$ICONSET/icon_64x64.png"   "$ICONSET/icon_32x32@2x.png"
cp "$ICONSET/icon_256x256.png" "$ICONSET/icon_128x128@2x.png"
cp "$ICONSET/icon_512x512.png" "$ICONSET/icon_256x256@2x.png"
cp "$ICONSET/icon_1024x1024.png" "$ICONSET/icon_512x512@2x.png"

ICNS="/tmp/${EXECUTABLE_NAME}.icns"
iconutil -c icns "$ICONSET" -o "$ICNS"
echo "  ✅ 图标生成完成 ($(du -sh "$ICNS" | cut -f1))"

# ── 3. 构建 .app 包 ──────────────────────────────────
echo "▸ 构建 ${APP_DISPLAY_NAME}.app..."
APP_DIR="publish/${APP_DISPLAY_NAME}.app"
rm -rf "$APP_DIR"
mkdir -p "$APP_DIR/Contents/MacOS" "$APP_DIR/Contents/Resources"

cp -R "publish/${RID}/"* "$APP_DIR/Contents/MacOS/"
rm -f "$APP_DIR/Contents/MacOS/"*.pdb
find "$APP_DIR/Contents/MacOS" -type f ! -name "*.pdb" -exec chmod +x {} +
cp "$ICNS" "$APP_DIR/Contents/Resources/AppIcon.icns"

# 把 app.json 也复制到 app 包里，供运行时读取
cp "$CONFIG" "$APP_DIR/Contents/Resources/"

cat > "$APP_DIR/Contents/Info.plist" << EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleIdentifier</key>
    <string>${BUNDLE_ID}</string>
    <key>CFBundleName</key>
    <string>${APP_DISPLAY_NAME}</string>
    <key>CFBundleDisplayName</key>
    <string>${APP_DISPLAY_NAME}</string>
    <key>CFBundleExecutable</key>
    <string>${EXECUTABLE_NAME}</string>
    <key>CFBundleVersion</key>
    <string>${VERSION}</string>
    <key>CFBundleShortVersionString</key>
    <string>${VERSION}</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleInfoDictionaryVersion</key>
    <string>6.0</string>
    <key>LSMinimumSystemVersion</key>
    <string>${MIN_MACOS}</string>
    <key>NSHighResolutionCapable</key>
    <true/>
    <key>CFBundleIconFile</key>
    <string>AppIcon</string>
</dict>
</plist>
EOF
echo "  ✅ ${APP_DISPLAY_NAME}.app 构建完成"

# ── 4. 构建 DMG 安装盘 ───────────────────────────────
echo "▸ 构建 DMG 安装盘..."
DMG_STAGING="/tmp/dmg_staging"
rm -rf "$DMG_STAGING"
mkdir -p "$DMG_STAGING"

cp -R "$APP_DIR" "$DMG_STAGING/"
ln -s /Applications "$DMG_STAGING/Applications"

# 修复脚本：无扩展名的可执行文件，显示为 exec 图标
cat > "$DMG_STAGING/修复打不开-双击运行" << 'FIXSCRIPT'
#!/bin/bash
APP_NAME="知时"
EXEC_NAME="Zhishi"
APP_PATH="/Applications/${APP_NAME}.app"
EXEC_PATH="${APP_PATH}/Contents/MacOS/${EXEC_NAME}"

echo "正在修复「${APP_NAME}」的访问权限..."
xattr -cr "$APP_PATH" 2>/dev/null
chmod +x "$EXEC_PATH" 2>/dev/null

if [ -f "$EXEC_PATH" ]; then
    echo ""
    echo "✅ 修复完成！现在可以正常打开「${APP_NAME}」了。"
else
    echo ""
    echo "⚠️  未找到 ${APP_PATH}"
    echo "   请先将「${APP_NAME}」拖入 Applications 文件夹，再运行此脚本。"
fi
echo ""
echo "按任意键关闭..."
read -n 1
FIXSCRIPT
chmod +x "$DMG_STAGING/修复打不开-双击运行"

DMG_FILE="publish/${APP_DISPLAY_NAME}-${VERSION}-macOS-arm64.dmg"
rm -f "$DMG_FILE"
hdiutil create \
  -volname "${APP_DISPLAY_NAME}" \
  -srcfolder "$DMG_STAGING" \
  -ov -format UDZO \
  "$DMG_FILE" >/dev/null 2>&1

DMG_SIZE=$(du -sh "$DMG_FILE" | cut -f1)
echo "  ✅ DMG 安装盘构建完成 (${DMG_SIZE})"

# ── 5. 清理中间文件 ──────────────────────────────────
rm -rf "publish/${RID}" "publish/${APP_DISPLAY_NAME}.app"
rm -rf "$ICONSET" "$ICNS" "$DMG_STAGING"

echo ""
echo "🎉 打包完成！"
echo "   📦 ${DMG_FILE}  (${DMG_SIZE})"
echo ""
