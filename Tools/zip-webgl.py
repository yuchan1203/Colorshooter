"""고정 빌드 폴더(Builds/ColorShooter)를 검사하고 배포용 ZIP으로 묶는다.

사용: python Tools/zip-webgl.py 0.3.2
결과: Builds/Zip Files/ColorShooter v0.3.2.zip (안의 맨 위 폴더는 ColorShooter v0.3.2/)
검사: 빌드 파일 네 개가 모두 있고 그 밖의 빌드 파일이 없는지, index.html이 그 파일과 반응형 템플릿을 쓰는지,
      index.html의 productVersion이 주어진 버전과 같은지. 하나라도 틀리면 ZIP을 만들지 않고 끝낸다.
"""

import pathlib
import re
import sys
import zipfile

ROOT = pathlib.Path(__file__).resolve().parent.parent
BUILD = ROOT / "Builds" / "ColorShooter"
ZIP_DIR = ROOT / "Builds" / "Zip Files"
NAME = BUILD.name  # Unity가 빌드 파일 이름을 폴더 이름으로 짓는다
BUILD_FILES = [f"{NAME}.data.br", f"{NAME}.framework.js.br", f"{NAME}.loader.js", f"{NAME}.wasm.br"]
# 템플릿이 복사하지만 index.html이 쓰지 않는 파일
SKIP = {"TemplateData/unity-logo-title-footer.png"}


def fail(message):
    sys.exit(f"ZIP을 만들지 않았습니다: {message}")


def check(version):
    if not (BUILD / "index.html").is_file():
        fail(f"{BUILD}에 index.html이 없습니다")
    build_dir = BUILD / "Build"
    present = sorted(p.name for p in build_dir.iterdir() if p.is_file())
    missing = [f for f in BUILD_FILES if f not in present]
    extra = [f for f in present if f not in BUILD_FILES]
    if missing:
        fail(f"빌드 파일이 없습니다: {missing}")
    if extra:
        fail(f"예상하지 않은 빌드 파일이 있습니다: {extra}")
    if (build_dir / f"{NAME}.data.br").stat().st_size == 0:
        fail("data.br가 0바이트입니다(아직 쓰는 중일 수 있습니다)")

    html = (BUILD / "index.html").read_text(encoding="utf-8")
    for f in BUILD_FILES:
        if f'/{f}"' not in html:
            fail(f"index.html이 {f}를 가리키지 않습니다")
    if "unity-stage" not in html:
        fail("index.html이 반응형 템플릿(unity-stage)이 아닙니다")
    found = re.search(r'productVersion:\s*"([^"]*)"', html)
    if not found or found.group(1) != version:
        fail(f"index.html의 productVersion이 {found.group(1) if found else '없음'}입니다(기대 {version})")


def make_zip(version):
    ZIP_DIR.mkdir(parents=True, exist_ok=True)
    target = ZIP_DIR / f"ColorShooter v{version}.zip"
    top = f"ColorShooter v{version}"
    if target.exists():
        print(f"같은 이름의 ZIP을 덮어씁니다({target.stat().st_size / 1e6:.1f}MB)")
    count = 0
    with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as zf:
        for path in sorted(BUILD.rglob("*")):
            if not path.is_file():
                continue
            rel = path.relative_to(BUILD).as_posix()
            if rel in SKIP:
                continue
            zf.write(path, f"{top}/{rel}")
            count += 1
    print(f"{target} ({target.stat().st_size / 1e6:.1f}MB, 파일 {count}개)")


def main():
    # 윈도 콘솔(cp949)에서도 한글 안내가 깨지지 않게 한다.
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
    if len(sys.argv) != 2 or not re.fullmatch(r"\d+\.\d+\.\d+", sys.argv[1]):
        sys.exit("사용: python Tools/zip-webgl.py 0.3.2")
    version = sys.argv[1]
    check(version)
    make_zip(version)


if __name__ == "__main__":
    main()
