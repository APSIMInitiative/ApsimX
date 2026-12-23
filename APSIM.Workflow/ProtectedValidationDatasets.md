# Protected validation datasets

This guide describes how to add a password-protected dataset to the Azure Batch
validation workflow. The Lincoln 2021 wheat dataset is used as an example.

## 1. Create and check the archive

1. In Windows Explorer, right-click the input file and choose **7-Zip > Add to
   archive**. Select the **7z** archive format, enter and confirm the password,
   and choose AES-256 encryption. Select **Encrypt file names**.
2. Save the archive in the repository alongside the expected input. For this
   example, the archive is
   `Tests/Validation/Wheat/data/Lincoln2021.7z`.
3. Extract the archive to a separate temporary directory using the password. 
   Use the `Extract Here` option to confirm it contains `Lincoln2021.xlsx` directly, not inside an extra folder,
   and that the extracted file matches the original. The model
   [LincolnUni.apsimx](../Tests/Validation/Wheat/LincolnUni.apsimx) expects
   `data/Lincoln2021.xlsx` relative to the model.
4. Add the archive to Git and remove the unencrypted input from the tracked
   files. Review the changes before committing to ensure the unencrypted file
   and the password are not included. Removing a previously committed file does
   **not** remove it from Git history.

Store and share the password through an approved secure channel, not in the
repository, PR description, logs, or command history. Follow the repository's
contribution guidance for changes to observed data.

## 2. Add the GitHub Actions secret

An authorised maintainer must add the archive password to the repository whose
workflow runs the validation, normally `APSIMInitiative/ApsimX`:

1. Open the repository on GitHub and select **Settings > Secrets and variables
   > Actions > Secrets**.
2. Select **New repository secret**.
3. Set **Name** to `LINCOLN_2021_PASSWORD` and **Secret** to the exact archive
   password, then select **Add secret**. Ask a maintainer if you lack access.

Alternatively, an organisation secret can be used if it is accessible to this
repository. Do not rely on an environment secret unless the job is configured
to use that environment. See GitHub's
[secrets documentation](https://docs.github.com/en/actions/how-tos/write-workflows/choose-what-workflows-do/use-secrets).

## 3. Pass the secret to Azure

The name must match at each step:

1. In the **Create Azure Validation Jobs** step of
   [run-model-validations.yml](../.github/workflows/run-model-validations.yml),
   add the secret to `env` alongside the existing dataset passwords:

   ```yaml
   LINCOLN_2021_PASSWORD: ${{ secrets.LINCOLN_2021_PASSWORD }}
   ```

2. In `CreateJobs` in [Azure.cs](Azure.cs), add it alongside the other
   password environment variables:

   ```csharp
   envVars.Add("LINCOLN_2021_PASSWORD", Environment.GetEnvironmentVariable("LINCOLN_2021_PASSWORD"));
   ```

   These settings are passed to each Azure Batch task. Treat the Azure task
   environment and access to it as sensitive; do not print the password.

3. In `run_setup` in [workflow.sh](workflow.sh), after the bundled `7zz` is
   moved into the working directory, extract the archive to the model's
   expected directory. For example:

   ```bash
   lincoln_2021_wheat=./ApsimX/Tests/Validation/Wheat/data/
   7zz x $lincoln_2021_wheat/Lincoln2021.7z -o$lincoln_2021_wheat -p"$LINCOLN_2021_PASSWORD"
   unset LINCOLN_2021_PASSWORD
   ```

The workflow currently runs on `pull_request_target` and is restricted to the
`APSIMInitiative` repository owner. That event uses the base branch's workflow
definition, so changes to the GitHub Actions YAML must be present on the base
branch before they take effect for a PR validation run.

## 4. Submit and verify validation

Commit the archive and required code changes, and submit them through the
appropriate PR process. The
[packaging script](../.github/workflows/scripts/split-large-files.sh) includes
`Tests`, `Prototypes`, `Examples`, the build output, and the bundled `7zz` in
`upload.tar.zst`; no separate archive upload rule is needed for files under
those directories. Azure tasks download that package and run `run_setup`
before the model.

Run the model validation workflow after the secret and workflow changes are
available. Check the Azure task result and validation output for the affected
model, not just the GitHub job submission: submission success does not mean
the Azure tasks have completed. Confirm that the observed data is present in
the model's results.

If extraction fails, check the exact archive name and casing, archive contents
and output path, password and secret name, and availability of `./7zz`. Check
the task logs without exposing the password. Also test a missing or incorrect
password to ensure setup reports failure instead of continuing to validation.

For Lincoln 2021 specifically, check that the YAML secret mapping and GitHub
secret exist, and that the extraction command fails explicitly. Do not assume
an in-progress local edit has already been committed or deployed.
