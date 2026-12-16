# Contributing

## Workflow

1. Update your local `main` branch before starting work.
2. Create a focused branch from `main`, using `feature/<short-name>` or `fix/<short-name>`.
3. Keep changes small and commit related changes together. Use a short, descriptive commit subject, for example `Fix sensor chart labels`.
4. Build and run the Avalonia app with the commands in `README.md` and check the result before opening a pull request.
5. Open a pull request against `main`. Explain the change, note how it was checked, and include screenshots for visible UI changes.
6. Address review feedback and merge only after the automated build succeeds.

## Repository hygiene

- Do not commit generated `bin/`, `obj/`, or Visual Studio `.vs/` files.
- Keep required source files and input data under version control.
- Avoid unrelated changes in a pull request.
