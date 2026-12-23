#!/bin/bash
cd "$(dirname "$0")"; source ./common.sh
mcs -out:test.exe -langversion:latest UnityStub.cs Test.cs $GAME 2>&1 | grep -v warning
