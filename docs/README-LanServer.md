# TE2_LanServer 1.0.4

需要 Linux、Docker 和 Docker Compose。已包含固定版本 Photon DLL。

从 TE2_Lan 工坊包中复制整个 `TE2_LanServer` 文件夹到服务器。
修改 `compose.yaml` 中的 `TE2_ADVERTISE_ADDRESS`（默认 `127.0.0.1`）和 `TE2_ADVERTISE_PORT`（默认 `5055`）。
修改端口时，也将 `ports` 中冒号左侧的端口改为相同值；右侧 `5055/udp` 保持不变。
放行对应 UDP 端口，在此文件夹运行：

```bash
docker compose up -d
```

玩家在自定义联机模组填相同地址和端口，地区选“自定义”。
更新已有部署：保留自己在 `compose.yaml` 中填写的配置，更新文件后运行 `docker compose up -d --build`。
日志：`docker compose logs -f`；停止：`docker compose down`。
`TE2_VERBOSE` 默认 `false`；需要详细日志时，在 `compose.yaml` 中改为 `"true"`，然后重新运行 Compose。
最多 64 个连接；满额拒绝新连接，已有玩家不会因此被踢出。
停止或更新会清空房间。来源见 `NOTICE.txt`；Docker/Linux 实际运行尚未实测。
