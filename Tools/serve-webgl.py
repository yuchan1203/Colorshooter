"""Brotli(.br)로 압축한 Unity WebGL 빌드를 로컬에서 여는 간이 서버.

일반 정적 서버는 .br 파일에 Content-Encoding 헤더를 붙이지 않아 Unity 로더가 빌드를 읽지 못한다.
이 서버는 .br 파일에 Content-Encoding: br과 원래 확장자의 MIME 형식을 붙인다.

사용: python Tools/serve-webgl.py [빌드 폴더] [--port 8000]
빌드 폴더를 주지 않으면 저장소의 Builds/ColorShooter를 연다. 이 컴퓨터(127.0.0.1)에서만 열린다.
"""

import argparse
import functools
import http.server
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
DEFAULT_BUILD = ROOT / "Builds" / "ColorShooter"

# .br을 뗀 확장자별 형식
MIME = {
    ".js": "application/javascript",
    ".wasm": "application/wasm",
    ".data": "application/octet-stream",
    ".symbols.json": "application/json",
}


class Handler(http.server.SimpleHTTPRequestHandler):
    def guess_type(self, path):
        name = str(path)
        if name.endswith(".br"):
            inner = name[:-3]
            for ext, mime in MIME.items():
                if inner.endswith(ext):
                    return mime
            return "application/octet-stream"
        return super().guess_type(path)

    def end_headers(self):
        if self.path.split("?", 1)[0].endswith(".br"):
            self.send_header("Content-Encoding", "br")
        # 빌드를 다시 만든 뒤 새로고침하면 바로 새 파일을 받도록 캐시를 끈다.
        self.send_header("Cache-Control", "no-store")
        super().end_headers()


def main():
    # 윈도 콘솔(cp949)에서도 한글 안내가 깨지지 않게 한다.
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("folder", nargs="?", default=str(DEFAULT_BUILD), help="빌드 폴더 (index.html이 있는 곳)")
    parser.add_argument("--port", type=int, default=8000)
    args = parser.parse_args()

    folder = pathlib.Path(args.folder).resolve()
    if not (folder / "index.html").is_file():
        sys.exit(f"index.html이 없습니다: {folder}")

    handler = functools.partial(Handler, directory=str(folder))
    with http.server.ThreadingHTTPServer(("127.0.0.1", args.port), handler) as server:
        print(f"{folder} 를 http://127.0.0.1:{args.port}/ 에서 엽니다. 끝내려면 Ctrl+C.")
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass


if __name__ == "__main__":
    main()
