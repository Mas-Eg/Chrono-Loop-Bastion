#!/bin/bash
cd "$(dirname "$0")"; source ./common.sh
mcs -out:world.exe -langversion:latest UnityStub.cs WorldTest.cs $C/World/*.cs 2>&1 | grep -v warning
