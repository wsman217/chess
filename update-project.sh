#!/bin/sh

git pull origin main
docker build -t chess
docker run -d --name chess --restart unless-stopped -p 127.0.0.1:8081:8080 chess