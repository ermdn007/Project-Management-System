# COEN423 – Web Application Security Analysis: project files

**Student:** Erdem Duman (22101830) · **Lecturer:** Ahmed Hussain · **Option 3 – Web Application Security Analysis**

This package accompanies the technical report (`Report.pdf`). It contains the source code of the system that was analysed and hardened, and the scripts, configuration and raw outputs used to find, demonstrate and measure each vulnerability. All attacks were run **only against an isolated local laboratory instance** (empty database, `localhost`); no real network or third-party system was scanned.

## What is in the package

| Path | Content |
|---|---|
| `Report.pdf` | The technical report |
| `Diagrams/` | Architecture / trust-boundary diagram and the risk chart (SVG) used in the report |
| `Backend/` | ASP.NET Core (net9.0) API, EF Core migrations, security components (`Backend/Common/`) |
| `Backend.Tests/` | xUnit tests (255 at submission time) |
| `Frontend/` | React 19 + TypeScript + Vite client; Vitest tests in `Frontend/src/lib/` (14) |
| `docs/guvenlik/kanit/` | Evidence: laboratory setup (`lab_kur.sh`), attack / verification scripts (`probe*.py`, `bench_*.py`), recorded before / after outputs (`*_once_*`, `*_sonra_*`), OWASP ZAP plan, runner and report (`zap_*`), cryptography demonstrations (`kripto_demo/` password hashing: unsalted SHA-256 vs BCrypt; `probe10_jwt_imza.py` JWT signature integrity) |
| `.github/dependabot.yml` | Automated dependency-vulnerability monitoring configuration |

Folder and file names under `docs/guvenlik/kanit/` are in Turkish (working language of the project): `once` = before the fix, `sonra` = after the fix, `cikti` = output, `kanit` = evidence.

## Environment used

.NET SDK 9.0.318, Node.js 24.19.0 (npm), Python 3.14.7, `dotnet-ef` 9.0.9, Git Bash (the lab scripts are POSIX shell and call PowerShell on Windows), Windows 10. OWASP ZAP 2.17.1 is **not** included (download the official portable release; the runner script expects it in `ZAP_DIR`).

## How to verify

```
cd Backend.Tests && dotnet test          # backend unit tests
cd Frontend && npm install && npm test   # Vitest
cd Frontend && npm run build             # type-check + production build
cd Frontend && npm audit                 # dependency audit
```

## How to reproduce the laboratory

```
sh docs/guvenlik/kanit/lab_kur.sh        # empty database, API on http://localhost:5199 (see header of the script)
cd /tmp && python -I <package>/docs/guvenlik/kanit/probe4_token_iptali.py
sh docs/guvenlik/kanit/zap_calistir.sh   # OWASP ZAP active scan against the laboratory only
```

The `*_once_*` files are outputs recorded **before** each fix; running the probes against this code reproduces the **after** behaviour. The laboratory uses a throw-away database and test-only credentials created by `lab_kur.sh`; nothing in the package belongs to a real deployment. Secrets (JWT key, connection strings) are not stored in the repository: they are supplied through `dotnet user-secrets` or environment variables (`Jwt__Key`, `ConnectionStrings__Default`).
