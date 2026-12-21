<!--
RAPOR (COEN423, Option 3). Görünen metin İngilizce (teslim dili); HTML yorum satırlarındaki notlar Türkçe ve PDF'e girmez.
Durum (21 Aralık 2026): tüm bölümler dolduruldu. Açık kalanlar [TODO] ile işaretli:
  - kapak: proje başlığı onayı + teslim tarihi
  - kaynaklar: atıflar [1]-[12], KAYNAKLAR.md'deki ADAY kaynaklara göre yazıldı; geliştirici doğrulayana kadar "aday". Doğrulanmayan
    kaynağın atıfı metinden çıkarılır; atıf cümleleri yalnız arama özetlerinde görülenlerle sınırlıdır (tam metin okunmadı).
  - risk puanları yazarın (Claude'un) taslağı; geliştirici gözden geçirecek ("my own judgement" ifadesi buna göre kalır ya da değişir)
  - ekran görüntüsü yok (isteğe bağlı), şekiller: fig_architecture.svg, fig_risk.svg
  - İngilizce dil akıcılığı: gözden geçirilmeli
Sayıların kaynağı: BULGULAR.md, RISK_TABLOSU.md, OLCUMLER.md, kanit/*. Burada olmayan sayı uydurulmaz.
-->

# Web Application Security Analysis of a Task-Management System: Vulnerability Assessment, Hardening and Risk Reduction

## Cover page

- **Course code:** COEN423
- **Course title:** Security of Computer Systems & Networks
- **Project title:** Web Application Security Analysis of a Task-Management System: Vulnerability Assessment, Hardening and Risk Reduction <!-- [TODO: başlığı geliştirici onaylasın] -->
- **Student name / ID:** Erdem Duman / 22101830
- **Lecturer:** Ahmed Hussain
- **Submission date:** [TODO: teslimden bir hafta önce girilecek]
- **Selected option:** Option 3 – Web Application Security Analysis

## Abstract

This report documents a security review of a working web application: a role-based task and project tracking system (ASP.NET Core API, React client) that began as a learning project for an organisation and is now used for coursework. Working only against an isolated local laboratory instance, I identified 14 weaknesses by code review, hand-written attack scripts and an OWASP ZAP active scan; demonstrated how each can be exploited; implemented a secure-coding fix for each; and re-ran the same tests to measure the difference. The weaknesses fall into broken authentication, insecure session and token management, missing hardening headers, unsafe file handling, vulnerable dependencies, broken access control and error handling. Before remediation the highest-rated weakness was an unauthenticated registration endpoint that made the first visitor an administrator; after remediation no weakness is rated above "Medium". The risk-score total (the author's own 1–5 × 1–5 judgement) fell from 139 to 51. A final ZAP scan of 48,437 requests produced three low or informational alerts, all assessed as accepted. The controls that held under test (parameterised queries, output escaping, per-task authorisation, BCrypt password storage) are reported as well, together with the limits of what was and was not tested.

## Table of contents

<!-- [TODO: PDF aracı sayfa numaralı içindekiler üretecek] -->

1. Introduction
2. Problem statement
3. Objectives
4. Literature review
5. Methodology
6. System description
7. Threat analysis
8. Vulnerability analysis
9. Risk assessment table
10. Implementation and demonstration
11. Results
12. Security recommendations
13. Limitations
14. Conclusion
- References
- Appendix A: Evidence index and reproducibility

## 1. Introduction

### 1.1 Background

Task-tracking systems are routine internal tools: they hold who is responsible for what, comments, attached files and a history of changes. The system analysed here began as a learning project built for an organisation's day-to-day task tracking and is now used for two university courses, with a possible later deployment. It has four roles (administrator, full-access user, work-access user, visitor), per-task permissions, free-form tables per task, notes with attachments, reports, a calendar and an activity log.

Like most web applications it combines several layers where security mistakes accumulate: account management, session handling, authorisation on every endpoint, file upload and download, third-party packages, and the browser that finally renders the data. Security review is often postponed until a system is close to deployment; this project instead reviews the system while it is still cheap to change, and records the evidence.

### 1.2 Importance of security

The system stores personal data (names, e-mail addresses, phone numbers, an activity history of who did what) and working data that some users must not see (private tasks). A weakness in authentication lets an outsider act as a legitimate user; a weakness in authorisation lets one user read or change another's work; a weakness in file handling can turn an uploaded document into a delivery mechanism for hostile content; and a weakness in dependencies can be inherited without any mistake in the project's own code. Because the audit log is meant to be trusted evidence of who did what, anything that lets a user act under another identity also undermines accountability. Passwords remain widely used and, as the comparative study in [6] shows, hard to replace, which is why their handling deserves particular care.

## 2. Problem statement

A web application can look finished — features work, tests pass — while still containing weaknesses that an attacker can exploit with simple tools. The problem addressed here is practical: **which security weaknesses had accumulated in this application, how can each be demonstrated safely, what is the smallest secure-coding change that removes it, and how much does the risk actually fall afterwards?** Two further questions matter for the credibility of the answer: what did the review *not* cover, and which controls were tested and found to hold?

## 3. Objectives

1. Identify vulnerabilities in a working web application, in an isolated laboratory only, without scanning or touching any real network or third-party system.
2. Demonstrate each attack safely and explain how it works.
3. Implement a secure-coding fix for each weakness and measure the before/after difference with the same test.
4. Rate the risk before and after with an explicit scale, and state what risk remains.
5. Demonstrate cryptography fundamentals that the application relies on: password hashing and token signing (Section 10.4).
6. Document the findings, the evidence and the limits in a form that others can reproduce.

## 4. Literature review

<!-- Atıflar KAYNAKLAR.md'deki ADAY kaynaklara göre; geliştirici doğrulayana dek taslak. Cümleler özetlerde görülenle sınırlı. -->

**Password storage and guessing.** Provos and Mazières argue that password hashes with a fixed computational cost weaken as hardware gets faster, and that a secure scheme must be able to raise its cost over time; their *bcrypt* is built on that principle with a tunable cost parameter [1]. This is the scheme the application uses. A second line of work looks at how attackers guess passwords in practice: Weir et al. train a probabilistic context-free grammar on previously disclosed passwords and report that it cracked 28 % to 129 % more passwords than a standard cracking tool in their experiments [2]. Together they explain why *both* a slow hash and a sensible password policy matter, which is the combination examined in findings B-02 and B-03 and in the demonstration of Section 10.4. Florêncio, Herley and van Oorschot review what password research implies for administrators' policy decisions such as composition rules, expiry and lockouts [8]; this informed the choice to rate-limit login attempts per address rather than lock accounts (Section 10.2). More broadly, Bonneau et al. compare password-replacement schemes against 25 usability, deployability and security properties and find that none matches every benefit of passwords [6], which is the reason the project hardens password handling rather than replacing it.

**Sessions and tokens.** Fu et al. examined the client authentication of 27 web sites and found that weaknesses often came from careless use of authenticators held in cookies [4]. Findings B-04 (tokens that cannot be revoked) and B-05 (a token accepted in the address) are of the same family. For the JSON Web Token format the application uses, the IETF's best-current-practice document stresses verifying the signature algorithm and rejecting unsigned tokens [9], which is what the forged-token tests of Section 10.4 exercise.

**Injection and output handling.** Halfond, Viegas and Orso classify SQL-injection attacks by injection mechanism and attack intent and analyse prevention techniques [5]; the application is protected by parameterised queries (Section 8.15). Content Security Policy is a browser-side defence against script injection; Weichselbaum et al. analysed 26,011 distinct policies and report that bypasses existed in 94.72 % of them, mainly because of domain whitelists, and propose nonce-based policies [7]. This is why the recommendations (Section 12) suggest a nonce-based policy for the web client rather than a whitelist.

**Testing and tools.** Doupé, Cova and Vigna evaluated eleven black-box web vulnerability scanners against a deliberately vulnerable application and identify which tasks are hardest for them, such as crawling complex applications [3]. This frames the interpretation of the ZAP scan in this project: an automated scanner complements, but does not replace, reading the code and writing targeted tests (Section 13). For file upload, the community catalogues the weakness as unrestricted upload of dangerous file types [10], [11].

## 5. Methodology

### 5.1 Tools used

| Tool | Purpose |
|---|---|
| OWASP ZAP 2.17.1 [12] | Automated active scan driven by an automation plan (OpenAPI import, active scan, report) |
| Python 3 scripts (standard library only) | Attack and verification probes: registration, brute force, token handling, headers, horizontal access, input handling, file type, JWT forgery |
| curl | Manual requests and header inspection |
| Browser (Chrome) | Checking that fixes behave correctly in the real user interface |
| xUnit (backend), Vitest (frontend) | Regression tests for every fix |
| `npm audit`, `dotnet list package --vulnerable` | Dependency vulnerability checks |
| .NET console demonstration with BCrypt.Net-Next 4.2.0 | Password-hashing comparison (Section 10.4) |

Tools that were **not** used: Nmap, Wireshark, Nessus, OpenVAS and the Kali tool set. No network scanning was needed because the only target was one local web application.

### 5.2 Environment setup

All attacks ran against an **isolated laboratory instance** created by a script (`kanit/lab_kur.sh`): a freshly built API on `localhost:5199` with an empty SQLite database and a throw-away administrator account supplied through configuration. The real development database was never used by any attack. Host: Windows 10; .NET SDK 9.0.318; Node.js 24.19.0; Python 3.14.7. The laboratory runs the API in its development configuration (which exposes the API description used by ZAP); the production configuration differs in that the API documentation is not exposed. No third-party system or real network was scanned.

### 5.3 Approach

1. **Review and test.** Read the code of the security-relevant paths (authentication, authorisation, file handling, error handling, configuration) and wrote one probe per hypothesis. Each finding is labelled *verified* (reproduced in the laboratory), *code reading* (derived from code, not executed) or *refuted* (the defence held).
2. **Rate.** Score likelihood and impact on a documented scale (Section 9).
3. **Fix and re-measure.** Implement the smallest secure-coding change, add a regression test, then re-run the same probe to produce a before/after pair. Where a probe's "before" output was recorded, it is kept as evidence.
4. **Scan.** After the manual work, run an OWASP ZAP active scan against the fixed laboratory instance as an independent check; fix what it found.
5. **Report limits.** Record what was not tested.

### 5.4 Ethics

Only the author's own application was attacked, only in the local laboratory. No real user data was involved: laboratory accounts and passwords are synthetic. The weaknesses described are fixed in the delivered code.

## 6. System description

The application is a three-tier web system (Figure 1).

![Figure 1. Architecture and trust boundaries](fig_architecture.svg)

- **Client:** a React 19 / TypeScript single-page application built with Vite. It stores the session token in the browser's `localStorage` and renders user text as plain text.
- **API:** ASP.NET Core (.NET 9) with Entity Framework Core. It is organised into modules (authentication, users, tasks, custom tables, routine work log, notes with attachments, tags, reports, activity log, trash, notifications), each with a controller and a service. Authorisation rules are enforced in the service layer, not in the controllers or the client.
- **Data:** a relational database (SQLite in this configuration, parametrised through Entity Framework Core) and a file store for attachments; files are stored under server-generated GUID names.
- **Identity and sessions:** accounts have an e-mail address and a BCrypt password hash. A successful login returns a signed JSON Web Token (HS256) valid for seven days.
- **Roles:** administrator; full-access user; work-access user; visitor (read-only). Individual tasks can be private or public, and per-task grants can raise a user's rights on that task only.
- **Audit:** an activity log records who did what; personal data can be anonymised on request while the log entries remain.

**Trust boundaries.** The browser is untrusted: every request crossing from Zone 1 to Zone 2 is validated, authenticated and authorised again, and hiding a button in the client is treated as cosmetic. The data stores are reached only through the API.

## 7. Threat analysis

**Assets.** Account credentials (password hashes) and session tokens; the content of tasks, notes and tables, including private tasks; uploaded attachments; the audit log; and the availability of the service.

**Adversaries considered.**

| ID | Adversary | Capability |
|---|---|---|
| A1 | Unauthenticated remote user | Can reach every public endpoint and the login page |
| A2 | Authenticated low-privilege user (visitor / work-access) | Valid account, tries to read or change data it should not (horizontal and vertical escalation) |
| A3 | Holder of a stolen or outdated token | Has a valid-looking token for an account whose state has since changed |
| A4 | Malicious file uploader | Can upload files and may try to make others' browsers execute them |

**Attack surface.** Authentication and registration endpoints; user-administration endpoints; task, table and note APIs; attachment upload and download; spreadsheet import; the browser's storage; HTTP response headers; third-party packages; error responses.

**Threats and the findings that evidence them.**

| Threat | Adversary | Findings |
|---|---|---|
| Take over the system by creating or becoming an administrator | A1 | B-01 |
| Guess credentials without being slowed down; use trivially weak passwords | A1 | B-02, B-03 |
| Keep using a token after the account was disabled, demoted or its password changed; steal a token from a URL | A3 | B-04, B-05 |
| Escalate rights or read other users' private work | A2 | B-10 (and refuted: horizontal access, IDOR) |
| Deliver hostile content through uploads; crash the server with crafted names | A4 | B-07, B-12, B-13 |
| Abuse missing browser-side protections | A1–A4 | B-06, B-14 |
| Exploit vulnerable third-party code | A1 | B-08 |
| Learn internals from error messages | A1 | B-11 |

The categories above are the author's own grouping for this system; no formal threat-modelling method was applied.

## 8. Vulnerability analysis

Each subsection states what the weakness was, how the attack works, and the evidence. Fixes and before/after measurements follow in Section 10. File names refer to the evidence in Appendix A. Status: **V** = verified in the laboratory; **C** = derived from code reading.

### 8.1 B-01 Open registration; first user becomes Administrator (V) — broken authentication

*What.* `POST /api/auth/register` could be called without any credentials. The first account ever created became an Administrator and every later account became a work-access user.
*How the attack works.* On a fresh installation the first visitor registers and owns the system; afterwards anyone on the network can create accounts and obtain a valid token.
*Evidence.* `probe1_*`.

### 8.2 B-02 Account input not validated (V) — weak password policy

*What.* A password of `"1"`, an e-mail of `"notanemail"` and blank names were all accepted with HTTP 200.
*How.* Trivial passwords make guessing and dictionary attacks succeed immediately [2], [8].
*Evidence.* `probe1_*`.

### 8.3 B-03 No brute-force protection on login (V) — broken authentication

*What.* 60 consecutive wrong passwords for one account all returned 401 with no delay, lock or limit; the correct password was then accepted.
*How.* An attacker can try passwords at the speed of the network until one works.
*Evidence.* `probe1_*`, `probe2_*`.

### 8.4 B-04 Tokens cannot be revoked; role read from the token (V) — insecure session management

*What.* After an administrator anonymised a user, the user's old token still worked for `/api/users/me`. The caller's role was taken from the `role` claim inside the token rather than from the database, and the token had no version marker; lifetime was seven days. A role change therefore had no effect until the token expired.
*How.* Anyone holding an old token — stolen earlier, or belonging to a demoted or removed person — keeps the old rights for up to a week. This matches the family of authenticator-handling weaknesses described in [4].
*Evidence.* `probe4_once_cikti.txt`: a user demoted from full access to visitor could still create a task (200) with the old token; after a password change and after anonymisation the old token still returned 200.

### 8.5 B-05 Token accepted in the URL query string (V) — insecure session management

*What.* `…/attachments/…/download?access_token=<jwt>` returned 200 without an `Authorization` header.
*How.* URLs are recorded in browser history, proxy and server logs, and may be sent in `Referer` headers; a token placed there leaks to all of them.
*Evidence.* `probe8_once_cikti.txt`. Related (code reading, C): the client keeps the token in `localStorage`, which a script injected into the page could read; no such injection was found (Section 8.15).

### 8.6 B-06 Security headers missing (V) — security misconfiguration

*What.* Responses carried only `Server: Kestrel`; no `Content-Security-Policy`, `X-Content-Type-Options`, `X-Frame-Options` or `Strict-Transport-Security`.
*How.* Without `nosniff` a browser may guess a content type and execute a file as a script; without frame protection the pages can be embedded for click-jacking; the version banner helps fingerprinting.
*Evidence.* `probe5_once_cikti.txt` (200, 401, 404 and download responses).

### 8.7 B-07 No file-type validation on upload (V) — insecure file upload

*What.* A file `secret.html` (content type `text/html`, containing a `<script>` element) was accepted; the declared content type came from the client and was stored. Mitigating factor: downloads were served as attachments, so the browser did not execute them in place.
*How.* If uploads are later served inline, or opened by another program, hostile content reaches other users; a file whose extension and content disagree can bypass naive checks [10], [11].
*Evidence.* `probe7_dev_cikti.txt` (HTML, `.exe`, and a type-spoofed file accepted).

### 8.8 B-08 Vulnerable dependencies (V) — known vulnerable component

*What.* `npm audit` reported 7 advisories (1 critical in the build tool, 5 high, 1 moderate), including the spreadsheet library `xlsx` 0.18.5 (prototype pollution and denial of service by crafted input) for which no fixed version exists on npm. The NuGet audit reported a high-severity advisory in a transitive SQLite native package (2.1.10).
*How.* The project inherits any weakness of a package it uses, without having written a line of the vulnerable code. Whether the build-tool advisory affects anything beyond the development server was not verified (assumed to be limited to it).
*Evidence.* Audit output recorded in `BULGULAR.md`; before/after in Section 10.3.

### 8.9 B-09 No way for users to change their own password (C) — weak credential management

*What.* No endpoint or screen allowed a user to change their password. Because accounts are created by the administrator (after B-01 was fixed), the administrator would know every user's initial password, and users could not replace it.
*How.* An administrator-known permanent credential weakens the accountability the audit log is supposed to provide.

### 8.10 B-10 Visitor role could write (V) — broken access control

*What.* The visitor role is meant to be read-only. Services for custom tables and the work log rejected visitors, but the service that creates general notes did not: a visitor could create a note on a public task (HTTP 200).
*How.* A rule enforced in some services and forgotten in one is a typical access-control gap; hiding the button in the client does not protect the endpoint.
*Evidence.* `probe6_*`, `probe7_*`.

### 8.11 B-11 Error responses leaked internal names (V) — information disclosure

*What.* A 400 response for an invalid value (for example an invalid `priority`) contained an internal class name and the parser's line position, in both development and production configurations.
*How.* Internals help an attacker plan further requests.
*Evidence.* `probe7_*`.

### 8.12 B-12 Very long file extension caused an unhandled error (V) — input validation

*What.* A 300-character file extension in an upload caused an unhandled exception (HTTP 500, empty body) because the extension supplied by the client was appended to the stored file name.
*How.* Crafted input turns into a server error; in other contexts the same pattern leads to path or file-system problems.
*Evidence.* `probe7_*`.

### 8.13 B-13 Concurrent update and delete returned HTTP 500 (V, found by ZAP) — error handling

*What.* ZAP sent a `PUT` and a `DELETE` for the same status record at nearly the same time; the database reported a concurrency conflict that the application did not handle, and the client received a bare 500.
*How.* A burst of conflicting requests produces server errors; the logs fill with unhandled-exception traces.
*Evidence.* `zap_cikti/` and the application log of the scan (one 500 in 48,437 requests).

### 8.14 B-14 API description served without security headers (V, found by ZAP) — misconfiguration

*What.* `swagger.json` lacked `X-Content-Type-Options` because the documentation middleware ran before the security-headers middleware. Documentation is enabled only in the development configuration.
*Evidence.* `zap_cikti/zap_rapor.json` (first scan); absent in the final scan.

### 8.15 Controls that held (refuted hypotheses)

These were tested and are reported because they show the defences that work.

- **SQL injection.** Search fields were sent `' OR 1=1--` and `'; DROP TABLE Users;--`; the API answered normally and the table remained. Entity Framework Core uses parameterised queries, which keep data separate from the query structure [5].
- **Stored cross-site scripting.** A payload such as `<img src=x onerror=…>` is stored verbatim by the API but returned as `application/json` with `nosniff`, and the React client renders it as text (the page title did not change; the code contains no `innerHTML` or `dangerouslySetInnerHTML`).
- **Horizontal and vertical access control.** For unrelated work-access and visitor users, all 18 endpoints of a private task answered 403 or 404; the write endpoints of a public task answered 403; the administrator-only endpoints (permissions, export, anonymise) answered 403 for an ordinary user.
- **File-name tricks.** `..\..\evil.html`, `../../etc/passwd.txt` and double extensions did not reach the file system: stored names are GUIDs and the download name is encoded in `Content-Disposition`.
- **Insecure direct object reference on attachments.** A user without access to a private task could not read its attachment (404/403), nor reach it through a mismatched task or note identifier (403). The initial suspicion was wrong.
- **Password storage.** Passwords are hashed with BCrypt (code reading; see Section 10.4 for a measured comparison). Cracking the stored hashes was not attempted against the real scheme beyond the demonstration.

## 9. Risk assessment table

**Scale.** Likelihood (L): 1 very low (special conditions and skill) · 2 low · 3 medium (any authenticated user or network access suffices) · 4 high (easy, well-known method) · 5 almost certain (unauthenticated, single request). Impact (I): 1 negligible (nothing disclosed) · 2 low (one user, reversible) · 3 medium (another user's data or function) · 4 high (account takeover, privilege escalation) · 5 very high (whole system or administrator). **Score = L × I.** Bands: 1–4 Low · 5–9 Medium · 10–16 High · 17–25 Critical.

**The scores are my own judgement, not measurements.** "Verified" in Section 8 refers only to a weakness having been reproduced, not to its score. B-13 and B-14 were found after the other fixes, so their "before" scores describe the state at that moment.

| ID | Weakness | Course topic | Before (L×I) | Score | After (L×I) | Score | Residual risk |
|---|---|---|---|---|---|---|---|
| B-01 | Open registration; first user is Admin | Broken authentication | 5×5 | 25 Critical | 1×5 | 5 Medium | The first administrator's password comes from configuration and must be stored carefully |
| B-02 | Account input not validated | Weak password policy | 4×3 | 12 High | 1×3 | 3 Low | Length rule only; no check against lists of common or leaked passwords |
| B-03 | No brute-force protection | Broken authentication | 4×4 | 16 High | 2×4 | 8 Medium | Per-address limit: a distributed attack passes, users behind one address affect each other; no account lock by design |
| B-04 | Tokens not revocable; role from token | Insecure session management | 3×4 | 12 High | 2×3 | 6 Medium | Token still valid seven days; a stolen token works until revoked by a password change or anonymisation; old tokens without version marker valid until the next password change |
| B-05 | Token accepted in URL | Insecure session management | 3×4 | 12 High | 1×4 | 4 Low | Token still kept in `localStorage`: readable if script injection is ever found |
| B-06 | Security headers missing | Misconfiguration | 3×3 | 9 Medium | 2×3 | 6 Medium | No content-security policy for the web client itself; HSTS not observable in the HTTP laboratory |
| B-07 | No upload type validation | Insecure file upload | 3×4 | 12 High | 2×3 | 6 Medium | Only leading bytes are checked; archive contents are not inspected; no malware scanning; older attachments untouched |
| B-08 | Vulnerable dependencies | Known vulnerable component | 3×4 | 12 High | 1×3 | 3 Low | New packages may get advisories; monitoring configured but active only once published; legacy `.xls` no longer importable |
| B-09 | No password-change flow | Weak credential management | 3×3 | 9 Medium | 1×3 | 3 Low | — |
| B-10 | Visitor could write notes | Broken access control | 3×2 | 6 Medium | 1×2 | 2 Low | Open decision: visitors can still create reports |
| B-11 | Errors leaked internal names | Information disclosure | 3×1 | 3 Low | 1×1 | 1 Low | — |
| B-12 | Long extension → HTTP 500 | Input validation | 3×2 | 6 Medium | 1×2 | 2 Low | — |
| B-13 | Concurrent update/delete → 500 | Error handling | 3×1 | 3 Low | 1×1 | 1 Low | Only this exception type is mapped |
| B-14 | API description without headers | Misconfiguration | 2×1 | 2 Low | 1×1 | 1 Low | Documentation exists only in development |

![Figure 2. Risk scores before and after](fig_risk.svg)

| Band | Before | After |
|---|---|---|
| Critical (17–25) | 1 | 0 |
| High (10–16) | 6 | 0 |
| Medium (5–9) | 4 | 5 |
| Low (1–4) | 3 | 9 |
| **Sum of scores** | **139** | **51** (−63 %) |

The sum is a convenient summary of my own scores; it is not an independent measurement of risk reduction.

## 10. Implementation and demonstration

### 10.1 Attack demonstrations (laboratory only)

Each weakness in Section 8 has a script in `kanit/` that issues the attack requests against the laboratory instance and prints the status codes. The scripts are deliberately small and use only the Python standard library, so each step can be read and reproduced.  The pattern used throughout is: record the attack's result on the vulnerable code (`*_once_*`), apply the fix, then run the identical script again (`*_sonra_*`).

*Example (B-04).* A work-access user is created and logs in. The administrator then demotes the user to visitor. The attack is the user's *old* token creating a task: before the fix the server answers 200, after the fix 403. The same script repeats the check after a password change and after anonymisation.

### 10.2 Security implementation (secure-coding solutions)

| ID | Fix | Regression tests |
|---|---|---|
| B-01 | Removed the public registration endpoint (now 404). Only an administrator can create accounts (non-admin 403, no token 401, the administrator role cannot be granted through the API 400, duplicate e-mail 409). The first administrator comes from configuration, and only when the database is empty. The registration page was removed from the client and an administrator form added. | 10 |
| B-02 | Central server-side input validator: a well-formed e-mail address, non-blank names and phone number, and a password of 10 to 72 bytes (BCrypt ignores input beyond 72 bytes, so a longer password would be silently truncated). Invalid input answers 400 with a message. | 11 |
| B-03 | Rate limit on the login endpoint: 10 attempts per minute per address (configurable). Account lock-out was deliberately *not* added, because it would let an attacker lock a victim out; this follows the trade-offs discussed in [8]. | lab measurement |
| B-04 | A per-user token version stored in the database and written into every token; on every request the token's version is compared with the database, and the user's **role is read from the database, not from the token**. A password change or anonymisation increments the version, so old tokens answer 401. Whoever changes their own password receives a fresh token. The client clears the session on 401. | 7 |
| B-05 | The server no longer accepts a token in the URL. The client downloads attachments with the `Authorization` header and displays them from an in-memory object URL. | lab + browser |
| B-06 | A middleware adds `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Permissions-Policy`, `Cache-Control: no-store`, a restrictive `Content-Security-Policy` for API responses, and `Strict-Transport-Security` outside development; the `Server` banner is removed. It also covers error responses. | 4 |
| B-07 | An allow-list of file types, a check that the leading bytes match the extension, and a content type chosen by the server, not the client. HTML, SVG, executables, scripts and extension-less files are rejected. | 17 |
| B-08 | `npm audit fix` and a NuGet update; `xlsx` removed and replaced by two maintained packages (`read-excel-file`, `write-excel-file`), with CSV parsing implemented in the client. The server caps spreadsheet imports at 5,000 rows, 100 columns and 2,000 characters per cell, so an oversized file is rejected with 400 even if the client check is bypassed. A Dependabot configuration monitors both ecosystems. | 5 (limits) + 14 (client) |
| B-09 | `PUT /api/users/me/password`: the current password is verified; the new one must be at least 10 characters and different; wrong current passwords share the login rate limit. | 7 |
| B-10 | The note-creation service rejects visitors like the other services; the button is hidden for visitors (cosmetic). | 1 |
| B-11 | A single error shape `{message, fields}`; internal names and positions are no longer returned. | — |
| B-12 | Only a short alphanumeric extension is kept; otherwise the file is stored without one. | 11 |
| B-13 | A central error mapper turns a database concurrency conflict into HTTP 409 with a clear message. | 3 |
| B-14 | The security-headers middleware now runs before the documentation middleware. | lab (`curl`) |

### 10.3 Before and after comparison

| ID | Probe | Before | After |
|---|---|---|---|
| B-01 | Register without credentials | 200, first user Admin | 404 (endpoint removed) |
| B-02 | Password `"1"`, e-mail `"notanemail"`, blank names | 200 (all accepted) | 400 (all rejected) |
| B-03 | 60 wrong passwords, then the correct one | 60 × 401, correct one accepted | 8 × 401, then 52 × 429; the correct password also answers 429 while the limit is full |
| B-04 | Old token after demotion / password change / anonymisation | 200 / 200 / 200 | 403 / 401 / 401 |
| B-05 | Download with `?access_token=` and no header | 200 | 401 (header-based download: 200) |
| B-06 | Security headers on 200, 401, 404, download | none; `Server: Kestrel` | all present, including on 403 and 400 |
| B-07 | Upload `.html`, `.exe`, type-spoofed file | accepted | rejected (400) |
| B-08 | `npm audit` / NuGet audit | 7 npm advisories / 1 high NuGet advisory | 0 npm advisories / NuGet clean |
| B-10 | Visitor creates a general note | 200 | 403 |
| B-13 | Concurrent `PUT` + `DELETE` of one record (ZAP) | 1 × HTTP 500 | 0 × 500, 1 × 409 |

*Cost.* The per-request database check added for B-04 raised the mean latency of an authenticated `GET /api/users/me` from 1.25 ms to 1.56 ms (+0.31 ms; 1,500 requests per condition, local database). Round-to-round variation inside one run (median 0.84–1.81 ms) is of the same size, so the figure is an indication, not a precise cost; it was not measured under load or on a different database.

### 10.4 Cryptography demonstrations

**Password hashing (`kanit/kripto_demo`).** Six synthetic users are stored two ways: with an unsalted SHA-256 digest and with BCrypt, using the same call and library version as the application. Two users share a password.

- With SHA-256 the two users' digests are **identical**, so a single table lookup cracks every account that shares a password. With BCrypt the two stored values are **different**, because each hash contains a random salt.
- The stored prefix shows the application's cost factor: `$2a$11$`, i.e. work factor 11 (the library default; the project did not set it explicitly).
- A 30-word dictionary cracked the **same 4 of 6 accounts under both schemes**: BCrypt does not protect a password that is in the attacker's dictionary. What differs is the cost per guess: on this machine, single core, about 6.36 million guesses/s for SHA-256 against about 9.6 guesses/s for BCrypt at factor 11, a ratio of about 6.6 × 10⁵ (661,037 and 662,778 in two runs). Extrapolating, one billion guesses take about 157 s with SHA-256 and about 3.3 years with BCrypt on one core. This agrees with the design argument of [1]. Each increment of the work factor roughly doubles the time (52, 105, 208 and 417 ms for factors 10 to 13).
- *Not measured:* graphics-card or other specialised hardware, multi-core attackers. The numbers describe one core of one machine.

The practical conclusion is that the slow salted hash and the password policy complement each other: BCrypt makes each guess expensive, but only a longer, less predictable password keeps the attacker from succeeding with few guesses [2], [8]. That is why B-02 (minimum length) and B-03 (rate limit) were fixed together.

**Token signing (`kanit/probe10_jwt_imza.py`).** The application signs tokens with HMAC-SHA-256 (a 32-byte signature) and validates the signature on each request. Against the laboratory:

| Attempt | Result |
|---|---|
| Legitimate work-access token on an administrator-only operation | 403 |
| Payload edited to `role = Admin`, original signature kept | **401** |
| `alg: none`, no signature, `role = Admin` | **401** |
| Signed with a guessed key (`secret`), `role = Admin` | **401** |
| Last bytes of the signature altered | **401** |
| Control: genuine administrator token | 200 |

This shows that the role cannot be changed without the signing key, in line with the best-current-practice requirement to verify the algorithm and reject unsigned tokens [9]. *Limits:* only these forgery types were tried; algorithm-confusion attacks do not apply because the application uses no asymmetric key; the signing key itself was not attacked.

### 10.5 Automated scan (OWASP ZAP)

After the manual work, a ZAP active scan was run against the fixed laboratory instance with the administrator's token: the API description supplied 96 addresses and the active scan sent **48,437 requests** in about 11 s (responses: 34,608 × 404, 8,779 × 400, 1,420 × 405, 1,403 × 200, 817 × 429 as the login rate limit engaged, 108 × 204, 64 × 415, 54 × 301, and after the fixes no 500). It reported **three alerts, none above low**:

| Alert | Level | Assessment |
|---|---|---|
| Persistent XSS weakness in a JSON response | Low (low confidence) | A status name `<script>alert(1);</script>` stored by the scanner is returned verbatim in JSON. Not exploitable here: `application/json`, `nosniff`, a `default-src 'none'` policy, and the client renders text. Accepted. A character restriction on such names would be defence in depth. |
| Sensitive information in URL | Informational | Triggered by the *name* of the `userId` query parameter; the value is a numeric identifier. False positive. |
| User-Agent fuzzer | Informational | Different responses to different user agents; not a risk. |

The scan also surfaced two real defects (B-13, B-14) that the manual work had not. Its limits are in Section 13. Two earlier runs were invalid because the authorisation header was not attached: in those runs every call to a protected endpoint was rejected with 401 (21,007 responses), which shows the authentication gate holds for unauthenticated clients but means those runs did not test the protected endpoints. They are not used for any conclusion.

## 11. Results

- **14 weaknesses** identified: 12 by code review and hand-written tests, 2 by the ZAP scan. All 14 were fixed. Distribution before remediation: 1 critical, 6 high, 4 medium, 3 low; after: 0 critical, 0 high, 5 medium, 9 low (Section 9).
- **Risk score total:** 139 → 51 (−63 %), the author's own scores.
- **Regression protection:** 255 backend tests and 14 frontend tests pass; the production build succeeds; `npm audit` reports 0 vulnerabilities and the NuGet audit is clean.
- **Independent check:** a ZAP active scan of 48,437 requests reported 3 low or informational alerts, assessed as accepted; no SQL-injection, reflected-XSS, path-traversal or command-injection findings.
- **Cryptography:** BCrypt (work factor 11) costs about 6.6 × 10⁵ times more per guess than unsalted SHA-256 on the measuring machine but still falls to a dictionary hit; forged and unsigned tokens are rejected.
- **Defences that held:** parameterised queries, output escaping, per-task authorisation, file-name handling.

## 12. Security recommendations

For deployment beyond a course project (not implemented here):

1. **Content-security policy for the web client.** The API sends a restrictive policy but the web client's host does not; adopt a nonce-based policy rather than a domain whitelist [7].
2. **Keep the token out of script reach.** Move it from `localStorage` to an `HttpOnly`, `Secure`, `SameSite` cookie (with protection against cross-site request forgery), or shorten the lifetime and add refresh tokens.
3. **Shorter token lifetime** than seven days.
4. **Account protection beyond a per-address limit:** progressive delays per account, alerting on repeated failures, and password checks against lists of common or leaked passwords [8].
5. **Review the BCrypt work factor** as hardware changes; the cost doubles per increment, and the machine in use today takes about 100 ms at factor 11 [1].
6. **Run behind a reverse proxy correctly:** forwarded-header handling so the rate limit sees the real client address.
7. **Uploads:** malware scanning, inspection of archive contents, and serving user files from a separate origin.
8. **Continuous checks:** dependency monitoring (configured), and an authenticated ZAP scan in the build pipeline for each role, not only the administrator.
9. **Input restrictions** on text fields such as status names (defence in depth for the one accepted ZAP alert).
10. **Policy decision:** whether visitors may create reports (currently allowed).
11. **Privacy:** legal review of the personal-data notice before real deployment.

## 13. Limitations

- One application, one reviewer, one laboratory configuration; the review is not an independent audit.
- The ZAP scan used the administrator's token only, covered the 96 addresses and example values derived from the API description, and lasted about 11 s; deep workflows (attachment content, spreadsheet import) were out of its scope. Automated black-box scanners are known to struggle with complex applications [3].
- Not tested: load and denial of service; malformed or malicious spreadsheet files beyond a formula-looking text value; deep attachment inspection and malware scanning; HSTS over real HTTPS; cracking the stored BCrypt hashes beyond the demonstration; distributed login attacks.
- Not assessed: whether logging and monitoring are adequate beyond the existence of the activity log; server-side request forgery; the cross-origin (CORS) configuration; cross-site request forgery (authentication uses a header token rather than a cookie, but this was not tested); and software supply-chain risks beyond the package audits. The review is therefore broad for a course project but not exhaustive.
- The risk scores are the author's judgement and could reasonably differ; the "sum of scores" is only a summary.
- The per-request latency cost of the token check is an indication, not a benchmark.
- Several findings are verified by reproduction but "after" states for some items rely on a single laboratory run.
- The login rate limit is per address; users behind one address (NAT) share it, and a distributed attacker is not stopped.
- Visitors can still create reports; this is recorded as an open policy decision, not a fixed defect.
- The literature review cites sources whose full texts were not all read in detail by the author at the time of writing; claims are limited to what each source's abstract states. <!-- [TODO: geliştirici kaynakları doğruladıktan sonra bu cümleyi kaldır ya da güncelle] -->

## 14. Conclusion

A review of this task-management application found 14 weaknesses, most of them classic: an open registration endpoint that handed the system to the first visitor, no protection against password guessing, tokens that could not be revoked and whose role could not be corrected, a token that travelled in URLs, missing hardening headers, unchecked uploads, a vulnerable dependency, and a few error-handling gaps. Each was reproduced safely in an isolated laboratory, fixed with a small, tested change, and re-measured with the same script. After remediation no weakness is rated above medium, and an independent active scan of 48,437 requests found nothing above low. The password-hashing demonstration adds a useful caution: a correct algorithm does not rescue weak passwords, so the password policy, the rate limit and the slow salted hash have to be read as one defence. The residual risks — a token that still lives for seven days, a per-address rate limit, no content-security policy for the web client — are stated rather than hidden, and Section 12 lists what a real deployment should add.

## References

<!-- Künyeler KAYNAKLAR.md'den; [TODO] geliştirici doğrulayacak (özellikle [4], [5], [6], [7] sayfa aralığı / DOI). Biçim: IEEE. -->

[1] N. Provos and D. Mazières, "A future-adaptable password scheme," in *Proc. USENIX Annual Technical Conf.*, Monterey, CA, USA, Jun. 1999, pp. 81–92.

[2] M. Weir, S. Aggarwal, B. de Medeiros, and B. Glodek, "Password cracking using probabilistic context-free grammars," in *Proc. 30th IEEE Symp. Security and Privacy*, Oakland, CA, USA, May 2009, pp. 391–405, doi: 10.1109/SP.2009.8.

[3] A. Doupé, M. Cova, and G. Vigna, "Why Johnny can't pentest: An analysis of black-box web vulnerability scanners," in *Detection of Intrusions and Malware, and Vulnerability Assessment (DIMVA 2010)*, LNCS 6201, Springer, 2010, pp. 111–131, doi: 10.1007/978-3-642-14215-4_7.

[4] K. Fu, E. Sit, K. Smith, and N. Feamster, "Dos and don'ts of client authentication on the Web," in *Proc. 10th USENIX Security Symp.*, Washington, DC, USA, Aug. 2001. <!-- [TODO: sayfa aralığı] -->

[5] W. G. J. Halfond, J. Viegas, and A. Orso, "A classification of SQL-injection attacks and countermeasures," in *Proc. Int. Symp. Secure Software Engineering (ISSSE)*, Mar. 2006. <!-- [TODO: sayfa aralığı] -->

[6] J. Bonneau, C. Herley, P. C. van Oorschot, and F. Stajano, "The quest to replace passwords: A framework for comparative evaluation of Web authentication schemes," in *Proc. IEEE Symp. Security and Privacy*, San Francisco, CA, USA, May 2012. <!-- [TODO: sayfa aralığı, DOI] -->

[7] L. Weichselbaum, M. Spagnuolo, S. Lekies, and A. Janc, "CSP is dead, long live CSP! On the insecurity of whitelists and the future of Content Security Policy," in *Proc. 23rd ACM Conf. Computer and Communications Security (CCS)*, Vienna, Austria, 2016. <!-- [TODO: sayfa aralığı, DOI] -->

[8] D. Florêncio, C. Herley, and P. C. van Oorschot, "An administrator's guide to Internet password research," in *Proc. 28th Large Installation System Administration Conf. (LISA14)*, Seattle, WA, USA, Nov. 2014, pp. 44–61.

[9] Y. Sheffer, D. Hardt, and M. Jones, "JSON Web Token best current practices," IETF, RFC 8725, Feb. 2020. [Online]. Available: https://datatracker.ietf.org/doc/html/rfc8725 <!-- [TODO: yazarları doğrula] -->

[10] OWASP Foundation, "Unrestricted file upload." [Online]. Available: https://owasp.org/www-community/vulnerabilities/Unrestricted_File_Upload

[11] MITRE, "CWE-434: Unrestricted upload of file with dangerous type." [Online]. Available: https://cwe.mitre.org/data/definitions/434

[12] OWASP ZAP Project, "ZAP 2.17.1." [Online]. Available: https://github.com/zaproxy/zaproxy/releases/tag/v2.17.1

## Appendix A: Evidence index and reproducibility

Evidence lives in `docs/guvenlik/kanit/` of the delivered project files. File names are Turkish: *once* = before, *sonra* = after, *cikti* = output.

| Finding | Evidence files |
|---|---|
| B-01, B-02, B-03 | `probe1_dogrulama.py`, `probe1_cikti.txt`; `probe2_duzeltme_sonrasi.py`, `probe2_cikti.txt` |
| B-04 | `probe4_token_iptali.py`, `probe4_once_cikti.txt`, `probe4_sonra_cikti.txt`; latency: `bench_gecikme.py`, `bench_once_cikti.txt`, `bench_sonra_cikti.txt` |
| B-05 | `probe8_token_adreste.py`, `probe8_once_cikti.txt`, `probe8_sonra_cikti.txt` |
| B-06 | `probe5_basliklar.py`, `probe5_once_cikti.txt`, `probe5_sonra_cikti.txt` |
| B-07 | `probe7_girdi_ve_hatalar.py`, `probe7_dev_cikti.txt`, `probe9_dosya_turu.py`, `probe9_sonra_cikti.txt` |
| B-09 | `probe3_parola_degistirme.py`, `probe3_cikti.txt` |
| B-10, B-11, B-12, refuted hypotheses | `probe6_yatay_yetki.py`, `probe6_once_cikti.txt`, `probe6_sonra_cikti.txt`, `probe7_*` |
| B-13, B-14, scan | `zap_plan.yaml`, `zap_calistir.sh`, `zap_cikti/zap_rapor.json`, `zap_cikti/zap_rapor.html` |
| Cryptography | `kripto_demo/` (source), `kripto_cikti.txt`; `probe10_jwt_imza.py`, `probe10_cikti.txt` |

**Reproducing.** `README.md` in the project files lists the prerequisites and commands. In short: build and test with `dotnet test` (backend) and `npm test`, `npm run build`, `npm audit` (frontend); build the laboratory with `sh docs/guvenlik/kanit/lab_kur.sh`; run any probe against it with `python -I <probe>.py`; run the scan with `sh docs/guvenlik/kanit/zap_calistir.sh`. All attack scripts target `localhost:5199` only.
