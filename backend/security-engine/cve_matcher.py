
import json
import os
import urllib.parse
import urllib.request
import urllib.error


NVD_API = "https://services.nvd.nist.gov/rest/json/cves/2.0"


def make_request(params, api_key=None):
    """Send a request to the NVD API."""

    url = NVD_API + "?" + urllib.parse.urlencode(params)

    headers = {
        "User-Agent": "IoT-Siege-Security-Engine/1.0"
    }

    api_key = api_key or os.getenv("NVD_API_KEY")

    if api_key:
        headers["apiKey"] = api_key

    request = urllib.request.Request(url, headers=headers)

    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            return json.loads(response.read().decode("utf-8"))

    except (urllib.error.URLError, TimeoutError) as error:
        raise RuntimeError(f"NVD API request failed: {error}")


def extract_cves(data):
    """Extract CVE IDs and CVSS scores from NVD results."""

    results = []

    for item in data.get("vulnerabilities", []):

        cve = item.get("cve", {})
        cve_id = cve.get("id")

        metrics = cve.get("metrics", {})
        cvss = None

        for metric_name in (
            "cvssMetricV40",
            "cvssMetricV31",
            "cvssMetricV30",
            "cvssMetricV2"
        ):
            metric_list = metrics.get(metric_name, [])

            if metric_list:
                cvss = metric_list[0].get(
                    "cvssData", {}
                ).get("baseScore")
                break

        results.append({
            "id": cve_id,
            "cvss": cvss
        })

    return results


def search_cves(keyword, api_key=None):
    """
    Search NVD using a product keyword.
    Returns candidate CVEs, not confirmed vulnerabilities.
    """

    if not keyword or not keyword.strip():
        return []

    params = {
        "keywordSearch": keyword,
        "resultsPerPage": 20
    }

    data = make_request(params, api_key)

    return extract_cves(data)


def search_cves_by_cpe(cpe_name, api_key=None):
    """
    Search NVD using an exact CPE product/version.
    Returns CVEs associated with that CPE.
    """

    if not cpe_name or not cpe_name.strip():
        return []

    params = {
        "cpeName": cpe_name,
        "isVulnerable": "",
        "resultsPerPage": 100
    }

    data = make_request(params, api_key)

    return extract_cves(data)


if __name__ == "__main__":

    print("IoT-Siege NVD CVE Matcher")
    print("------------------------")

    choice = input("1. Keyword search\n2. CPE search\nChoose: ")

    try:

        if choice == "1":
            keyword = input("Enter product name: ")
            findings = search_cves(keyword)

        elif choice == "2":
            cpe = input("Enter CPE name: ")
            findings = search_cves_by_cpe(cpe)

        else:
            print("Invalid choice.")
            raise SystemExit(1)

        print(json.dumps(findings, indent=4))
        print(f"\nTotal CVE candidates found: {len(findings)}")

    except RuntimeError as error:
        print("Error:", error)
