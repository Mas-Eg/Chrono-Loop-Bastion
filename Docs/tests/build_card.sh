#!/bin/bash
cd "$(dirname "$0")"; source ./common.sh
mcs -out:card.exe -langversion:latest UnityStub.cs CardTest.cs $GAME 2>&1 | grep -v warning
