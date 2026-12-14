
from fastapi import FastAPI, HTTPException
from pydantic import BaseModel
from scanner import scan_targets
from parser import parse_nmap_xml

app = FastAPI(title="IoT-Siege Security Engine")


class ScanRequest(BaseModel):
    targets: list[str]


@app.post("/scan")
def scan(request: ScanRequest):

    try:
        # Launch Nmap after validating all targets
        xml_file = scan_targets(request.targets)

        # Parse XML and generate security JSON
        results = parse_nmap_xml(xml_file)

        return results

    except ValueError as error:
        if "out_of_scope" in str(error):
            raise HTTPException(status_code=403, detail=str(error))
        raise HTTPException(status_code=400, detail=str(error))

    except Exception as error:
        raise HTTPException(status_code=500, detail=str(error))
