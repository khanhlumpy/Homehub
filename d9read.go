package main

import (
	"context"
	"encoding/json"
	"fmt"
	"io"
	"os"
	"strconv"
	"strings"
	"time"
	"xiaomi-home-cli/internal/miot"
)

func main() {
	if len(os.Args) == 2 && os.Args[1] == "maplogin" {
		mapLogin()
		return
	}
	if len(os.Args) != 4 {
		return
	}
	id := os.Args[2]
	var input struct {
		miot.Config
		MapSession string
		LastObject string
	}
	if json.NewDecoder(io.LimitReader(os.Stdin, 16<<20)).Decode(&input) != nil {
		return
	}
	cfg := input.Config
	dev, ok := cfg.Devices[id]
	if !ok || dev.DID != id || dev.Model != "dreame.vacuum.p2009" {
		return
	}
	if os.Args[1] == "parts" || os.Args[1] == "cloudparts" {
		params := []miot.GetPropertyParam{}
		for _, s := range []int{11, 10, 9} {
			for _, p := range []int{1, 2} {
				params = append(params, miot.GetPropertyParam{DID: id, SIID: s, PIID: p})
			}
		}
		ctx, cancel := context.WithTimeout(context.Background(), 4*time.Second)
		defer cancel()
		if os.Args[1] == "cloudparts" {
			c, err := miot.NewClient(&cfg)
			if err != nil {
				return
			}
			rows, err := c.GetProps(ctx, params)
			if err == nil {
				json.NewEncoder(os.Stdout).Encode(rows)
			}
			return
		}
		number, err := strconv.ParseUint(id, 10, 32)
		if err != nil {
			return
		}
		key, err := miot.ParseDeviceToken(dev.Token)
		if err != nil {
			return
		}
		addr := os.Args[3]
		if addr == "auto" {
			addr = dev.LocalIP
		}
		if addr == "" {
			return
		}
		raw, err := miot.LANCommand(ctx, miot.LANDevice{DID: uint32(number), Token: key, IP: addr}, "get_properties", params)
		if err == nil {
			os.Stdout.Write(raw)
		}
		return
	}
	n, e := strconv.ParseUint(id, 10, 32)
	if e != nil {
		return
	}
	token, e := miot.ParseDeviceToken(dev.Token)
	if e != nil {
		return
	}
	ip := os.Args[3]
	if ip == "auto" {
		ip = dev.LocalIP
	}
	if ip == "" {
		return
	}
	d := miot.LANDevice{DID: uint32(n), Token: token, IP: ip}
	ctx, cancel := context.WithTimeout(context.Background(), 4*time.Second)
	defer cancel()
	switch os.Args[1] {
	case "dock":
		result, err := miot.LANAction(ctx, d, 3, 1, []any{})
		if err == nil {
			if code, ok := result["code"].(float64); ok {
				fmt.Printf("code=%d\n", int(code))
			}
		}
	case "state":
		var p []map[string]any
		for _, k := range [][2]int{{2, 1}, {3, 1}, {4, 4}, {4, 2}, {4, 3}, {3, 2}} {
			p = append(p, map[string]any{"did": id, "siid": k[0], "piid": k[1]})
		}
		raw, err := miot.LANCommand(ctx, d, "get_properties", p)
		if err == nil {
			os.Stdout.Write(raw)
		}
	case "map", "watch":
		r, err := miot.LANAction(ctx, d, 6, 1, []any{map[string]any{"piid": 2, "value": "{\"req_type\":1,\"frame_type\":\"I\",\"force_type\":1}"}})
		if err != nil {
			return
		}
		var out struct {
			Out []struct {
				Piid  int
				Value any
			}
		}
		raw, _ := json.Marshal(r)
		if json.Unmarshal(raw, &out) != nil {
			return
		}
		var name string
		for _, v := range out.Out {
			s, _ := v.Value.(string)
			if len(s) == 0 {
				continue
			}
			if v.Piid == 1 {
				fmt.Print("data " + s)
				return
			}
			if v.Piid == 3 {
				name = strings.Split(s, ",")[0]
			}
		}
		if os.Args[1] == "watch" && input.MapSession != "" {
			if name == "" {
				name = input.LastObject
			} else if len(name) <= 1024 && !strings.ContainsAny(name, "\r\n") && strings.Contains("/"+name+"/", "/"+id+"/") {
				fmt.Println("object " + name)
			}
		}
		if name == "" || len(name) > 1024 {
			return
		}
		c, e := miot.NewClient(&cfg)
		if e != nil {
			return
		}
		cloud, stop := context.WithTimeout(context.Background(), 7*time.Second)
		defer stop()
		if input.MapSession != "" {
			fmt.Print(cloudFrame(cloud, input.MapSession, id, name))
			return
		}
		fmt.Print(c.ReadFrame(cloud, name))
	}
}
