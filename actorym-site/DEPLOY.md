# Actorym 官网部署说明

这是一个完全静态的网站，不需要数据库、Node.js 或任何后端服务。

## 1. 配置下载链接

打开根目录的 `site.config.js`，填写两个完整的 HTTPS 地址：

```js
window.ACTORYM_SITE_CONFIG = {
  version: "1.0.1",
  platform: "Windows 10 / 11 · x64",
  downloads: {
    standard: "https://你的普通版下载地址",
    singleFile: "https://你的单文件版下载地址"
  }
};
```

注意：

- 地址必须包含完整的 `https://`。
- 网站不会再添加 `downloads/` 或其他路径前缀。
- 点击下载按钮会在新标签页打开该地址。
- 网站不再显示校验文件入口。

## 2. 本地预览

在网站目录运行：

```powershell
python -m http.server 8080
```

然后访问 `http://localhost:8080`。

## 3. 部署

将 `actorym-site` 目录内的全部文件上传到网站根目录即可。网站可部署到普通虚拟主机、Nginx、GitHub Pages 或 Cloudflare Pages。

更新下载链接或版本号后，建议为 `site.config.js` 禁用长期缓存：

```nginx
location = /site.config.js {
    add_header Cache-Control "no-cache";
}
```
