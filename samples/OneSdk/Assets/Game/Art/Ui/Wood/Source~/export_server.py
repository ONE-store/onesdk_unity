"""Serves the repository and saves the wood UI sprites that export.html draws.

Run from anywhere:  python3 "Assets/Game/Art/Ui/Wood/Source~/export_server.py"
then open http://localhost:8766/Assets/Game/Art/Ui/Wood/Source~/export.html and press Export.

Only PNG files directly inside Assets/Game/Art/Ui/Wood/ can be written.
"""
import http.server
import os
import urllib.parse

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..", "..", "..", ".."))
TARGET = os.path.join(ROOT, "Assets", "Game", "Art", "Ui", "Wood")


class Handler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=ROOT, **kwargs)

    def do_PUT(self):
        name = urllib.parse.parse_qs(urllib.parse.urlparse(self.path).query).get("name", [""])[0]
        if not name.endswith(".png") or os.path.basename(name) != name:
            self.send_error(400, "a bare .png file name is required")
            return
        body = self.rfile.read(int(self.headers["Content-Length"]))
        with open(os.path.join(TARGET, name), "wb") as out:
            out.write(body)
        self.send_response(204)
        self.end_headers()
        print("saved", name, len(body), "bytes")


if __name__ == "__main__":
    http.server.ThreadingHTTPServer(("127.0.0.1", 8766), Handler).serve_forever()
