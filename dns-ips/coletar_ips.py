#!/usr/bin/env python3
"""Resolve um domínio várias vezes, em vários servidores DNS, e junta todos os IPs
que aparecem. Para quando passar N rodadas seguidas sem nenhum IP novo.

Uso:
    python3 coletar_ips.py omnifacil.com.br
    python3 coletar_ips.py omnifacil.com.br --parar 30 --intervalo 1 --max 500
    python3 coletar_ips.py www.omnifacil.com.br --csv saida.csv

Precisa do comando `dig` (já vem no macOS e na maioria dos Linux).
"""
import argparse
import csv
import ipaddress
import subprocess
import time
from collections import Counter
from datetime import datetime

RESOLVERS = ["", "1.1.1.1", "8.8.8.8", "208.67.222.222", "9.9.9.9"]  # "" = DNS do sistema


def resolver(dominio, servidor, tipo):
    cmd = ["dig", "+short", "+time=2", "+tries=1", dominio, tipo]
    if servidor:
        cmd.insert(1, "@" + servidor)
    try:
        saida = subprocess.run(cmd, capture_output=True, text=True, timeout=6).stdout
    except subprocess.TimeoutExpired:
        return [], []
    ips, nomes = [], []
    for linha in saida.splitlines():
        linha = linha.strip()
        if not linha or linha.startswith(";") or " " in linha:
            continue                      # ignora erros como "connection timed out"
        if linha.endswith("."):          # CNAME no caminho
            nomes.append(linha.rstrip("."))
            continue
        try:
            ipaddress.ip_address(linha)
            ips.append(linha)
        except ValueError:
            pass
    return ips, nomes


def main():
    p = argparse.ArgumentParser()
    p.add_argument("dominio")
    p.add_argument("--parar", type=int, default=20,
                   help="rodadas seguidas sem IP novo para encerrar (padrão 20)")
    p.add_argument("--intervalo", type=float, default=1.0,
                   help="segundos entre rodadas (padrão 1; o TTL costuma ser curto)")
    p.add_argument("--max", type=int, default=300, help="limite de rodadas (padrão 300)")
    p.add_argument("--ipv6", action="store_true", help="consultar também AAAA")
    p.add_argument("--csv", help="grava IP, vezes visto, primeira vez, servidores")
    a = p.parse_args()

    vistos = Counter()
    primeira = {}
    por_servidor = {}
    cnames = set()
    sem_novo = 0
    tipos = ["A", "AAAA"] if a.ipv6 else ["A"]

    print(f"Coletando IPs de {a.dominio} (Ctrl+C para parar)\n")
    rodada = 0
    try:
        while rodada < a.max and sem_novo < a.parar:
            rodada += 1
            novos = []
            for srv in RESOLVERS:
                for t in tipos:
                    ips, nomes = resolver(a.dominio, srv, t)
                    cnames.update(nomes)
                    for ip in ips:
                        if ip not in vistos:
                            novos.append(ip)
                            primeira[ip] = datetime.now().strftime("%H:%M:%S")
                        vistos[ip] += 1
                        por_servidor.setdefault(ip, set()).add(srv or "sistema")
            sem_novo = 0 if novos else sem_novo + 1
            print(f"rodada {rodada:4d} | total {len(vistos):4d} | novos {len(novos):3d} "
                  f"| sem novidade há {sem_novo:3d}" + (f" | {', '.join(novos)}" if novos else ""))
            time.sleep(a.intervalo)
    except KeyboardInterrupt:
        print("\nInterrompido.")

    motivo = "IPs pararam de mudar" if sem_novo >= a.parar else "limite de rodadas/interrupção"
    print(f"\nFim ({motivo}). {len(vistos)} IPs distintos em {rodada} rodadas.")
    if cnames:
        print("CNAMEs no caminho:", ", ".join(sorted(cnames)))

    # agrupa por /24 para ver os blocos
    blocos = Counter(".".join(ip.split(".")[:3]) + ".0/24" for ip in vistos if ":" not in ip)
    if blocos:
        print("\nBlocos /24:")
        for b, n in sorted(blocos.items()):
            print(f"  {b:20s} {n} IPs")

    print("\nIPs (ordenados):")
    def chave(ip):
        a = ipaddress.ip_address(ip)
        return (a.version, int(a))
    for ip in sorted(vistos, key=chave):
        print(f"  {ip:40s} visto {vistos[ip]:3d}x")

    if a.csv:
        with open(a.csv, "w", newline="") as f:
            w = csv.writer(f)
            w.writerow(["ip", "vezes", "primeira_vez", "servidores"])
            for ip in sorted(vistos, key=chave):
                w.writerow([ip, vistos[ip], primeira[ip], " ".join(sorted(por_servidor[ip]))])
        print(f"\nCSV gravado em {a.csv}")


if __name__ == "__main__":
    main()
