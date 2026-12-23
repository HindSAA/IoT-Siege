"""Minimal RTSP server for the IoT Siege camera (lab only).

Answers OPTIONS / DESCRIBE / SETUP / PLAY / TEARDOWN on port 554.
RTSP_AUTH=0 (weak default): everything is open, no password.
RTSP_AUTH=1: DESCRIBE/SETUP/PLAY need HTTP Basic credentials admin:$ADMIN_PASS,
otherwise the answer is 401 Unauthorized (this is what the engine checks).
There is no video: the point is a real, scannable RTSP service.
"""
import base64
import hmac
import os
import socketserver

SERVER = "IoT-Siege RTSP/0.1"
SDP = (
    "v=0\r\no=- 0 0 IN IP4 0.0.0.0\r\ns=Watchtower camera\r\n"
    "t=0 0\r\nm=video 0 RTP/AVP 96\r\na=rtpmap:96 H264/90000\r\n"
)
PUBLIC = "OPTIONS, DESCRIBE, SETUP, PLAY, TEARDOWN"


def make_handler(auth_on, password):
    expected = base64.b64encode(f"admin:{password}".encode()).decode()

    def authorized(headers):
        value = headers.get("authorization", "")
        scheme, _, token = value.partition(" ")
        return scheme.lower() == "basic" and hmac.compare_digest(token.strip().encode(), expected.encode())

    class Handler(socketserver.StreamRequestHandler):
        timeout = 5

        def reply(self, code, text, cseq, extra=None, body=""):
            lines = [f"RTSP/1.0 {code} {text}", f"CSeq: {cseq}", f"Server: {SERVER}"]
            lines += extra or []
            if body:
                lines += ["Content-Type: application/sdp", f"Content-Length: {len(body)}"]
            self.wfile.write(("\r\n".join(lines) + "\r\n\r\n" + body).encode())

        def handle(self):
            try:
                while True:
                    request = self.rfile.readline(4096).decode("latin-1").strip()
                    if not request:
                        return
                    headers = {}
                    while True:
                        line = self.rfile.readline(4096).decode("latin-1").strip()
                        if not line:
                            break
                        name, _, value = line.partition(":")
                        headers[name.strip().lower()] = value.strip()
                    method = request.split(" ")[0].upper()
                    cseq = headers.get("cseq", "0")
                    if method == "OPTIONS":
                        self.reply(200, "OK", cseq, [f"Public: {PUBLIC}"])
                    elif method in ("DESCRIBE", "SETUP", "PLAY"):
                        if auth_on and not authorized(headers):
                            self.reply(401, "Unauthorized", cseq, ['WWW-Authenticate: Basic realm="Watchtower"'])
                        elif method == "DESCRIBE":
                            self.reply(200, "OK", cseq, body=SDP)
                        else:
                            self.reply(200, "OK", cseq, ["Session: 12345678"])
                    elif method == "TEARDOWN":
                        self.reply(200, "OK", cseq)
                        return
                    else:
                        self.reply(405, "Method Not Allowed", cseq, [f"Public: {PUBLIC}"])
            except (OSError, ValueError):
                return

    return Handler


class Server(socketserver.ThreadingTCPServer):
    allow_reuse_address = True
    daemon_threads = True


def serve(port, auth_on, password):
    return Server(("0.0.0.0", port), make_handler(auth_on, password))


if __name__ == "__main__":
    serve(
        int(os.environ.get("RTSP_PORT", "554")),
        os.environ.get("RTSP_AUTH", "0") == "1",
        os.environ.get("ADMIN_PASS", "admin"),
    ).serve_forever()
