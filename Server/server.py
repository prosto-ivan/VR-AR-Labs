from http.server import BaseHTTPRequestHandler, HTTPServer
from datetime import datetime
import json
import os
import random

REPORTS_FILE = os.path.join(
    os.path.dirname(__file__),
    "reports.json"
)


class RequestHandler(BaseHTTPRequestHandler):

    def send_json(self, status_code, data):
        response = json.dumps(data, ensure_ascii=False).encode("utf-8")

        self.send_response(status_code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(response)))
        self.end_headers()

        self.wfile.write(response)

    def do_GET(self):
        if self.path == "/api/status":
            telemetry = {
                "cpuTemperature": round(random.uniform(40, 65), 1),
                "gpuLoad": random.randint(20, 90),
                "fanRpm": random.randint(900, 1800),
                "status": "Online",
                "serverTime": datetime.now().isoformat(timespec="seconds")
            }

            self.send_json(200, telemetry)
        else:
            self.send_json(404, {"error": "Endpoint not found"})

    def do_POST(self):
        if self.path != "/api/reports":
            self.send_json(404, {"error": "Endpoint not found"})
            return

        try:
            content_length = int(self.headers.get("Content-Length", 0))
            body = self.rfile.read(content_length).decode("utf-8")
            report = json.loads(body)

            reports = []

            if os.path.exists(REPORTS_FILE):
                with open(REPORTS_FILE, "r", encoding="utf-8") as file:
                    reports = json.load(file)

            reports.append(report)

            with open(REPORTS_FILE, "w", encoding="utf-8") as file:
                json.dump(reports, file, ensure_ascii=False, indent=2)

            self.send_json(201, {
                "success": True,
                "message": "Report saved",
                "reportsCount": len(reports)
            })

        except Exception as error:
            self.send_json(400, {
                "success": False,
                "message": str(error)
            })


server = HTTPServer(("127.0.0.1", 8000), RequestHandler)

print("REST API started")
print("GET:  http://127.0.0.1:8000/api/status")
print("POST: http://127.0.0.1:8000/api/reports")

server.serve_forever()