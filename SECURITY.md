# Security

## Reporting a problem

Please report security problems privately through GitHub: open the **Security** tab of this repository and choose **Report a vulnerability** ([direct link](https://github.com/befields/userland/security/advisories/new)). Please don't open a public issue for a security problem.

You can expect a first reply within a week. Once a fix is ready, it ships in a new build of the game and the report is credited, unless you'd rather stay anonymous.

## What's in scope

The game is a single offline HTML file (the Unity WebGL runtime and the game, packed into one page): it makes no network requests, stores only settings, saves and the booth's scoreboard in the browser's local storage, and shows player text only as plain text. Problems that break any of that are in scope, as are problems in the game's code in `game/` and in the build and test tools in this repository. Problems in the Unity runtime itself belong with Unity Technologies.

## How it's checked

Every push to main and every pull request runs CodeQL (JavaScript, C# and the workflows), a dependency review and a gitleaks secret scan of the full history. An OWASP ZAP baseline scan of the committed `userland.html` runs on every push to main and weekly. Dependabot alerts on vulnerable dependencies and opens pull requests to fix them. OpenSSF Scorecard runs weekly. CI can't rebuild the Unity player (that needs a Unity licence), so the browser tests and the ZAP scan run against the committed build; see the README.
