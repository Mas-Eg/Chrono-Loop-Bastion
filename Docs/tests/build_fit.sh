#!/bin/bash
cd "$(dirname "$0")"; source ./common.sh
mcs -out:fit.exe -langversion:latest UnityStub.cs FitTest.cs $C/Rendering/ModelFit.cs 2>&1 | grep -v warning
