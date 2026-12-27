package main

import (
	"context"
	"crypto/rand"
	"crypto/rc4"
	"crypto/sha1"
	"crypto/sha256"
	"encoding/base64"
	"encoding/binary"
	"encoding/json"
	"fmt"
	"io"
	"net/http"
	"net/http/cookiejar"
	"net/url"
	"strings"
	"time"
	"xiaomi-home-cli/internal/miot"
)

var b64 = base64.StdEncoding

type mapAuth struct{ User, Secret, Token string }

func trusted(u *url.URL) bool {
	return u != nil && u.Scheme == "https" && (u.Hostname() == "account.xiaomi.com" || strings.HasSuffix(u.Hostname(), ".xiaomi.com") || strings.HasSuffix(u.Hostname(), ".mi.com") || strings.HasSuffix(u.Hostname(), ".xiaomi.net"))
}
func mapLogin() {
	jar, _ := cookiejar.New(nil)
	c := http.Client{Jar: jar, Timeout: 135 * time.Second, CheckRedirect: func(r *http.Request, via []*http.Request) error {
		if len(via) > 5 || !trusted(r.URL) {
			return http.ErrUseLastResponse
		}
		return nil
	}}
	get := func(link string) ([]byte, *http.Response) {
		u, e := url.Parse(link)
		if e != nil || !trusted(u) {
			return nil, nil
		}
		resp, e := c.Get(link)
		if e != nil {
			return nil, nil
		}
		defer resp.Body.Close()
		if resp.StatusCode != 200 {
			return nil, nil
		}
		raw, _ := io.ReadAll(io.LimitReader(resp.Body, 1000000))
		return raw, resp
	}
	q := url.Values{"_qrsize": {"480"}, "qs": {"%3Fsid%3Dxiaomiio%26_json%3Dtrue"}, "callback": {"https://sts.api.io.mi.com/sts"}, "_hasLogo": {"false"}, "sid": {"xiaomiio"}, "_locale": {"vi_VN"}, "serviceParam": {""}, "_dc": {fmt.Sprint(time.Now().UnixMilli())}}
	raw, _ := get("https://account.xiaomi.com/longPolling/loginUrl?" + q.Encode())
	var info struct{ QR, LP string }
	if json.Unmarshal([]byte(strings.TrimPrefix(string(raw), "&&&START&&&")), &info) != nil || info.QR == "" {
		fmt.Println("error login")
		return
	}
	pic, _ := get(info.QR)
	if !strings.HasPrefix(http.DetectContentType(pic), "image/") {
		fmt.Println("error image")
		return
	}
	fmt.Println("qr " + b64.EncodeToString(pic))
	raw, _ = get(info.LP)
	var result struct {
		UserId              json.Number
		Ssecurity, Location string
	}
	if json.Unmarshal([]byte(strings.TrimPrefix(string(raw), "&&&START&&&")), &result) != nil || result.Ssecurity == "" || result.UserId == "" {
		return
	}
	_, resp := get(result.Location)
	if resp == nil {
		return
	}
	for _, cookie := range append(resp.Cookies(), jar.Cookies(resp.Request.URL)...) {
		if cookie.Name == "serviceToken" && cookie.Value != "" {
			auth, _ := json.Marshal(mapAuth{result.UserId.String(), result.Ssecurity, cookie.Value})
			fmt.Println("session " + b64.EncodeToString(auth))
			return
		}
	}
}
func cloudFrame(ctx context.Context, session, id, name string) string {
	var a mapAuth
	buf, e := b64.DecodeString(session)
	if e != nil || json.Unmarshal(buf, &a) != nil || a.Token == "" || a.User == "" {
		return "api login"
	}
	if !strings.Contains("/"+name+"/", "/"+id+"/") {
		return "api device"
	}
	secret, e := b64.DecodeString(a.Secret)
	if e != nil {
		return "api login"
	}
	nonce := make([]byte, 12)
	if _, e = rand.Read(nonce[:8]); e != nil {
		return "api nonce"
	}
	binary.BigEndian.PutUint32(nonce[8:], uint32(time.Now().Unix()/60))
	key := sha256.Sum256(append(secret, nonce...))
	crypt := func(data []byte) []byte {
		stream, _ := rc4.NewCipher(key[:])
		skip := make([]byte, 1024)
		stream.XORKeyStream(skip, skip)
		stream.XORKeyStream(data, data)
		return data
	}
	path := "/v2/home/get_interim_file_url"
	sign := func(fields string) string {
		v := sha1.Sum([]byte("POST&" + path + "&" + fields + "&" + b64.EncodeToString(key[:])))
		return b64.EncodeToString(v[:])
	}
	data, _ := json.Marshal(map[string]string{"obj_name": name})
	hash := sign("data=" + string(data))
	d := b64.EncodeToString(crypt(data))
	h := b64.EncodeToString(crypt([]byte(hash)))
	fields := url.Values{"data": {d}, "rc4_hash__": {h}, "signature": {sign("data=" + d + "&rc4_hash__=" + h)}, "_nonce": {b64.EncodeToString(nonce)}, "ssecurity": {a.Secret}}
	req, e := http.NewRequestWithContext(ctx, "POST", "https://sg.api.io.mi.com/app"+path, strings.NewReader(fields.Encode()))
	if e != nil {
		return "api request"
	}
	req.Header.Set("Content-Type", "application/x-www-form-urlencoded")
	req.Header.Set("MIOT-ENCRYPT-ALGORITHM", "ENCRYPT-RC4")
	req.Header.Set("x-xiaomi-protocal-flag-cli", "PROTOCAL-HTTP2")
	for k, v := range map[string]string{"userId": a.User, "serviceToken": a.Token, "yetAnotherServiceToken": a.Token, "locale": "vi_VN", "channel": "MI_APP_STORE"} {
		req.AddCookie(&http.Cookie{Name: k, Value: v})
	}
	client := http.Client{CheckRedirect: func(*http.Request, []*http.Request) error { return http.ErrUseLastResponse }}
	resp, e := client.Do(req)
	if e != nil {
		return "api network"
	}
	defer resp.Body.Close()
	if resp.StatusCode != 200 {
		return fmt.Sprintf("api status=%d", resp.StatusCode)
	}
	raw, _ := io.ReadAll(io.LimitReader(resp.Body, 65536))
	body, e := b64.DecodeString(strings.TrimSpace(string(raw)))
	if e != nil {
		return "api login"
	}
	var result struct {
		Code   int
		Result struct{ URL string }
	}
	if json.Unmarshal(crypt(body), &result) != nil {
		return "api login"
	}
	if result.Code != 0 || result.Result.URL == "" {
		return fmt.Sprintf("api code=%d", result.Code)
	}
	return miot.DownloadFrame(ctx, result.Result.URL)
}
