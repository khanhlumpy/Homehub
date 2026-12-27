package miot

import (
	"context"
	"fmt"
	"io"
	"net/http"
	"net/url"
	"regexp"
	"strings"
)

func (c *Client) ReadFrame(ctx context.Context, name string) string {
	var info struct{ URL string }
	e := c.postAPI(ctx, "/app/v2/home/get_interim_file_url", map[string]string{"obj_name": name}, &info)
	if e != nil {
		code := regexp.MustCompile("(code|status)=-?[0-9]+").FindString(e.Error())
		return fmt.Sprintf("api %s", code)
	}
	return DownloadFrame(ctx, info.URL)
}
func DownloadFrame(ctx context.Context, link string) string {
	u, e := url.Parse(link)
	if e != nil || u.Scheme != "https" || !strings.HasSuffix(u.Hostname(), ".mi.com") && !strings.HasSuffix(u.Hostname(), ".xiaomi.net") && !strings.HasSuffix(u.Hostname(), ".xiaomi.com") {
		return "url"
	}
	req, e := http.NewRequestWithContext(ctx, "GET", link, nil)
	if e != nil {
		return "request"
	}
	client := http.Client{CheckRedirect: func(*http.Request, []*http.Request) error { return http.ErrUseLastResponse }}
	resp, e := client.Do(req)
	if e != nil {
		return "network"
	}
	defer resp.Body.Close()
	if resp.StatusCode != 200 {
		return "http"
	}
	data, e := io.ReadAll(io.LimitReader(resp.Body, 4000001))
	if e != nil || len(data) > 4000000 {
		return "size"
	}
	return "data " + strings.TrimSpace(string(data))
}
