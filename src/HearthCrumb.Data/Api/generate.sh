#!/usr/bin/env bash
# Regenerates the Kiota client from openapi.yaml (F017). Requires: dotnet tool install --global Microsoft.OpenApi.Kiota
set -euo pipefail
cd "$(dirname "$0")"
kiota generate -l CSharp -d openapi.yaml -c HearthCrumbApiClient -n HearthCrumb.Data.Api.Client -o ./Client --clean-output
