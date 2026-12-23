#!/bin/bash
cd "$(dirname "$0")"; source ./common.sh
mcs -out:grid.exe -langversion:latest UnityStub.cs GridTest.cs $GAME 2>&1 | grep -v warning
