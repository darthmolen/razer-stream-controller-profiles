#!/usr/bin/env python3
"""
Convert Loupedeck Live S profile to Razer Stream Controller format
Converts ActionImages/*.png + ActionMetadata/*.json to ActionIcons/*.ict
"""

import json
import base64
import os
import re
from pathlib import Path
import shutil
import zipfile

# Paths
ORIGINAL_PROFILE = Path("original_dev_profile")
OUTPUT_DIR = Path("converted_profile")
ACTION_IMAGES = ORIGINAL_PROFILE / "ActionImages"
ACTION_METADATA = ORIGINAL_PROFILE / "ActionMetadata" / "icon-editor-v1"
OUTPUT_ACTION_ICONS = OUTPUT_DIR / "ActionIcons"

def clean_filename(filename):
    """Remove file extension and decode URL encoding"""
    name = filename.replace('.png', '').replace('.json', '')
    # Remove #70, #37 suffixes from PNG filenames
    name = re.sub(r'#\d+$', '', name)
    # URL decode
    name = name.replace('%7C', '|')
    return name

def read_png_as_base64(png_path):
    """Read PNG file and convert to base64"""
    with open(png_path, 'rb') as f:
        png_data = f.read()
    return base64.b64encode(png_data).decode('utf-8')

def extract_fabric_data(metadata_path):
    """Extract text and image data from Fabric.js metadata"""
    with open(metadata_path, 'r', encoding='utf-8') as f:
        data = json.load(f)

    # Parse the Fabric.js JSON
    fabric_json = json.loads(data.get('singleState', '{}'))
    objects = fabric_json.get('objects', [])

    text_content = ""
    image_base64 = None
    background_color = fabric_json.get('background', '#000000')

    # Extract text and image
    for obj in objects:
        if obj.get('type') == 'textbox':
            text_content = obj.get('text', '')
        elif obj.get('type') == 'image':
            src = obj.get('src', '')
            # Extract base64 from data URI
            if 'base64,' in src:
                image_base64 = src.split('base64,')[1].strip()

    return text_content, image_base64, background_color

def convert_color_to_int(hex_color):
    """Convert #RRGGBB to ARGB integer (0xAARRGGBB)"""
    if hex_color.startswith('#'):
        hex_color = hex_color[1:]
    # Add alpha channel (FF for opaque)
    return int('FF' + hex_color, 16)

def create_ict_file(action_id, text, image_base64, bg_color='#000000'):
    """Create .ict format JSON"""
    bg_int = convert_color_to_int(bg_color)

    ict_data = {
        "backgroundColor": bg_int,
        "items": []
    }

    # Add image if exists
    if image_base64:
        # Remove any whitespace from base64
        clean_base64 = image_base64.replace('\n', '').replace(' ', '')
        ict_data["items"].append({
            "image": clean_base64,
            "imageFileName": f"{action_id}.png",
            "imageColor": 4294967295,  # White (0xFFFFFFFF)
            "imageRotation": "None",
            "isVisible": True,
            "itemType": "Image",
            "area": {
                "x": 0,
                "y": 0,
                "width": 100,
                "height": 100
            }
        })

    # Add text if exists
    if text:
        ict_data["items"].append({
            "text": text,
            "originalText": None,
            "textColor": 4294967295,  # White
            "fontSize": 5,
            "fontName": "Brown Logitech Pan Light",
            "isVisible": True,
            "itemType": "Text",
            "area": {
                "x": 0,
                "y": 65,
                "width": 100,
                "height": 30
            }
        })

    return ict_data

def convert_icons():
    """Main conversion function"""
    # Create output directory
    OUTPUT_ACTION_ICONS.mkdir(parents=True, exist_ok=True)

    print("Converting icons from PNG to .ict format...")
    print(f"Source: {ACTION_IMAGES}")
    print(f"Output: {OUTPUT_ACTION_ICONS}")

    converted_count = 0
    skipped_count = 0

    # Process each PNG file
    for png_file in ACTION_IMAGES.glob("*.png"):
        base_name = clean_filename(png_file.name)

        # Find corresponding metadata file
        # Try exact match first, then with URL encoding
        metadata_files = list(ACTION_METADATA.glob(f"{base_name}.json"))
        if not metadata_files:
            # Try with different encodings
            encoded_name = base_name.replace('|', '%7C')
            metadata_files = list(ACTION_METADATA.glob(f"{encoded_name}.json"))

        # Try wildcards for files with suffixes like #70, #37
        if not metadata_files:
            # Try finding by prefix
            pattern = base_name.split('___')
            if len(pattern) >= 3:
                # For ChangeTouchPage/ChangeWorkspace actions, try with wildcards
                search_prefix = '___'.join(pattern[:3])
                metadata_files = list(ACTION_METADATA.glob(f"{search_prefix}*.json"))

        if not metadata_files:
            print(f"  Warning: No metadata found for {base_name}, skipping")
            skipped_count += 1
            continue

        metadata_file = metadata_files[0]

        try:
            # Extract data from metadata
            text, image_base64, bg_color = extract_fabric_data(metadata_file)

            # If no image in metadata, read PNG directly
            if not image_base64:
                image_base64 = read_png_as_base64(png_file)

            # Create .ict file
            ict_data = create_ict_file(base_name, text, image_base64, bg_color)

            # URL encode the filename for .ict (replace | with %7C)
            ict_filename = base_name.replace('|', '%7C') + '.ict'
            ict_path = OUTPUT_ACTION_ICONS / ict_filename

            with open(ict_path, 'w', encoding='utf-8') as f:
                json.dump(ict_data, f, indent=4)

            print(f"  [OK] Converted: {png_file.name} -> {ict_filename}")
            converted_count += 1

        except Exception as e:
            print(f"  [ERROR] Error converting {png_file.name}: {e}")
            skipped_count += 1

    print(f"\nConversion complete!")
    print(f"  Converted: {converted_count}")
    print(f"  Skipped: {skipped_count}")

    return converted_count

def copy_profile_files():
    """Copy and update ApplicationInfo.json and ProfileInfo.json"""
    print("\nCopying profile files...")

    # Copy ApplicationInfo.json and update deviceType
    app_info_src = ORIGINAL_PROFILE / "ApplicationInfo.json"
    app_info_dst = OUTPUT_DIR / "ApplicationInfo.json"

    with open(app_info_src, 'r', encoding='utf-8') as f:
        app_info = json.load(f)

    # Change device type to Razer Stream Controller
    app_info['deviceType'] = 'Loupedeck40'

    with open(app_info_dst, 'w', encoding='utf-8') as f:
        json.dump(app_info, f, indent=4)

    print(f"  [OK] Updated ApplicationInfo.json (deviceType -> Loupedeck40)")

    # Copy ProfileInfo.json as-is
    shutil.copy2(
        ORIGINAL_PROFILE / "ProfileInfo.json",
        OUTPUT_DIR / "ProfileInfo.json"
    )
    print(f"  [OK] Copied ProfileInfo.json")

    # Copy metadata folder
    shutil.copytree(
        ORIGINAL_PROFILE / "metadata",
        OUTPUT_DIR / "metadata",
        dirs_exist_ok=True
    )
    print(f"  [OK] Copied metadata folder")

def create_lp5_package():
    """Package converted profile as .lp5 file"""
    output_file = "star_citizen_razer_stream_controller.lp5"

    print(f"\nCreating .lp5 package: {output_file}")

    with zipfile.ZipFile(output_file, 'w', zipfile.ZIP_DEFLATED) as zipf:
        for root, dirs, files in os.walk(OUTPUT_DIR):
            for file in files:
                file_path = Path(root) / file
                arcname = file_path.relative_to(OUTPUT_DIR)
                zipf.write(file_path, arcname)
                print(f"  Added: {arcname}")

    print(f"\n[OK] Created {output_file}")
    print(f"  You can now import this into Loupedeck software!")

if __name__ == "__main__":
    print("=" * 60)
    print("Loupedeck Profile Converter")
    print("Live S (Loupedeck50) -> Razer Stream Controller (Loupedeck40)")
    print("=" * 60)

    # Run conversion
    convert_icons()
    copy_profile_files()
    create_lp5_package()

    print("\n" + "=" * 60)
    print("DONE!")
    print("=" * 60)
