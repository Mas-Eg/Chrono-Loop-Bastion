#!/bin/bash
cd "$(dirname "$0")"; source ./common.sh
mcs -out:ui.exe -langversion:latest UnityStub.cs UiTest.cs $GAME $UI 2>&1 | grep -v warning
