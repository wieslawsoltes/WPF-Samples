#!/usr/bin/env python3
"""Assemble the GitHub Pages static site for all 22 LibreWPF + FerroUI WPF Samples."""

from __future__ import annotations

import argparse
import pathlib
import shutil
import sys

SAMPLES = [
    "CalculatorDemo",
    "ConcentricRingsDemo",
    "CubeAnimationDemo",
    "CustomComboBox",
    "DataBindingDemo",
    "DropShadow",
    "EditingExaminerDemo",
    "ExpenseIt",
    "FontDialog",
    "GeometryDesignerDemo",
    "GraphingCalculatorDemo",
    "HexSphereDemo",
    "HtmlToXamlDemo",
    "LayoutTransitionsDemo",
    "ParticlesDemo",
    "PhotoFlipperDemo",
    "PhotoStoreDemo",
    "PhotoViewerDemo",
    "SlidePuzzleDemo",
    "StickyNotesDemo",
    "VideoViewerDemo",
    "WPFGallery",
]


def render_sample_html(template: str, sample: str) -> str:
    anchor = "  <title>LibreWPF FerroUI Sample</title>"
    if anchor not in template:
        raise ValueError(f"Expected anchor {anchor!r} in Shared/wwwroot/index.html")
    injected = (
        '  <meta name="librewpf-framework-base" content="../_framework/dotnet.js" />\n'
        f'  <meta name="librewpf-sample" content="{sample}" />\n'
        f"  <title>{sample} — LibreWPF FerroUI (WASM AOT)</title>"
    )
    html = template.replace(anchor, injected, 1)
    html = html.replace(
        ">Loading LibreWPF WebAssembly (AOT)…</p>",
        f">Loading {sample}…</p>",
        1,
    )
    html = html.replace(
        ">LibreWPF FerroUI</span>",
        f">{sample} · WASM AOT</span>",
        1,
    )
    if 'name="librewpf-framework-base" content="../_framework/dotnet.js"' not in html:
        raise RuntimeError("Missing librewpf-framework-base meta tag in generated HTML")
    if f'name="librewpf-sample" content="{sample}"' not in html:
        raise RuntimeError(f"Missing librewpf-sample meta tag for {sample}")
    return html


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--browser-dir", type=pathlib.Path, required=True)
    parser.add_argument("--framework-dir", type=pathlib.Path, required=True)
    parser.add_argument("--output-dir", type=pathlib.Path, required=True)
    args = parser.parse_args()

    browser_dir = args.browser_dir.resolve()
    framework_dir = args.framework_dir.resolve()
    output_dir = args.output_dir.resolve()

    portal_dir = browser_dir / "Portal"
    shared_www = browser_dir / "Shared" / "wwwroot"
    template_path = shared_www / "index.html"

    if not portal_dir.is_dir():
        raise FileNotFoundError(f"Portal directory not found: {portal_dir}")
    if not framework_dir.is_dir():
        raise FileNotFoundError(f"Published _framework directory not found: {framework_dir}")
    if not template_path.is_file():
        raise FileNotFoundError(f"Shared index.html template not found: {template_path}")

    if output_dir.exists():
        shutil.rmtree(output_dir)
    output_dir.mkdir(parents=True, exist_ok=True)

    # 1. Copy Portal landing page, styles, JS, and verified screenshots
    shutil.copytree(portal_dir, output_dir, dirs_exist_ok=True)

    # 2. Copy shared Release WASM AOT + Trimmed _framework/ bundle
    shutil.copytree(framework_dir, output_dir / "_framework")

    # 3. Generate all 22 sample sub-folders referencing ../_framework/dotnet.js
    template = template_path.read_text(encoding="utf-8")
    for sample in SAMPLES:
        sub = output_dir / sample
        sub.mkdir(parents=True, exist_ok=True)
        shutil.copy2(shared_www / "main.js", sub / "main.js")
        shutil.copy2(shared_www / "ferro-wpf-browser.mjs", sub / "ferro-wpf-browser.mjs")
        (sub / "index.html").write_text(render_sample_html(template, sample), encoding="utf-8")

    # 4. Prevent Jekyll from stripping _framework/
    (output_dir / ".nojekyll").write_text("", encoding="utf-8")

    # 5. Validate output structure and total size (< 950 MB)
    total_bytes = sum(p.stat().st_size for p in output_dir.rglob("*") if p.is_file())
    total_mb = total_bytes / (1024 * 1024)
    print(f"Assembled GitHub Pages site: {total_mb:.1f} MB ({len(SAMPLES)} sample sub-folders + portal)")
    if total_mb >= 950:
        raise RuntimeError(f"Site size {total_mb:.1f} MB exceeds 950 MB guard")

    for sample in SAMPLES:
        for fname in ("index.html", "main.js", "ferro-wpf-browser.mjs"):
            f = output_dir / sample / fname
            if not f.is_file() or f.stat().st_size == 0:
                raise RuntimeError(f"Missing or empty output file: {f}")

    for required in (
        output_dir / "index.html",
        output_dir / "_framework" / "dotnet.js",
        output_dir / "_framework" / "dotnet.native.wasm",
        output_dir / ".nojekyll",
    ):
        if not required.is_file():
            raise RuntimeError(f"Missing required output file: {required}")

    return 0


if __name__ == "__main__":
    sys.exit(main())
