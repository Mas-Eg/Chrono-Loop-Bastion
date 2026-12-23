#!/bin/bash
cd "$(dirname "$0")"; source ./common.sh
mcs -out:entropy.exe -langversion:latest UnityStub.cs EntropyTest.cs $GAME 2>&1 | grep -v warning
