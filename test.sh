#!/bin/bash
# Offline tests (Topaz.Tests). Ends with ALL PASS; exit 1 on any failure.
set -euo pipefail
cd "$(dirname "$0")"
dotnet run --project Topaz.Tests/Topaz.Tests.csproj -c Release
