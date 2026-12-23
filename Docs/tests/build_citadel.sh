#!/bin/bash
cd "$(dirname "$0")"; source ./common.sh
mcs -out:citadel.exe -langversion:latest UnityStub.cs CitadelTest.cs $GAME 2>&1 | grep -v warning
