---
name: update-readme
description: Use this skill when a new feature, route, or dependency is added to the project.
---

# Update README

Keep the root `README.md` current with implemented project changes.

1. Read `README.md` and inspect the relevant feature, route, configuration, and dependency manifests. Describe implemented behavior accurately; distinguish planned capabilities from available ones.
2. Update the README with a concise description of what changed, how to use the new feature or route, and any new dependencies added. Include relevant setup steps, configuration placeholders, commands, and route examples supported by the implementation. If no dependency was added, do not invent one.
3. Organize the README into **Project Overview**, **Features**, **Setup**, and **Dependencies** sections. Follow the existing README's title, formatting, tone, and section conventions where present. Reuse equivalent sections and add missing sections without duplicating or removing unrelated content.
4. Keep setup instructions reproducible. Verify commands against repository scripts and project files; do not claim an untested command was executed. Never include real credentials or personal data.
5. Review the resulting diff for accuracy, working relative links, and unrelated changes. Run `git diff --check` and report what documentation changed and what was verified.

This is an instruction-based skill: execute it by following these steps using repository file tools. No helper script or external service is required. Do not commit or push README changes unless requested.
