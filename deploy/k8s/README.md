# Deploying to Kubernetes

Four programs run in the `onboardloop` namespace: `web`, `api`, `worker` and `postgres`. A one-time job,
`migrate`, updates the database tables. Only `web` is reachable from outside.

## Before the first server deployment

1. Install Kubernetes on the server. [k3s](https://k3s.io) suits a single machine.
2. Copy `overlays/server/secrets.env.example` to `secrets.env` and choose the passwords. Keep a safe copy:
   the database keeps the passwords from its first start, so changing this file later does not change them.
3. Put your domain in `overlays/server/ingress.yaml` and create the certificate secret:
   `kubectl create secret tls onboardloop-tls -n onboardloop --cert=... --key=...`
   (create the namespace first with `kubectl apply -f base/namespace.yaml`).

## Release a version

Build and push the images from the repository root, with your version instead of `0.1.0`:

```bash
R=ghcr.io/sunilprasad/onboardloop V=0.1.0
for t in api worker migrator; do
  docker build -f deploy/docker/dotnet.Dockerfile --target $t -t $R-$t:$V . && docker push $R-$t:$V
done
docker build -f deploy/docker/web.Dockerfile -t $R-web:$V . && docker push $R-web:$V
```

Images on ghcr.io are private at first. Make them public, or give the cluster a pull secret.

Set the same version in `overlays/server/kustomization.yaml`, then:

```bash
kubectl delete job migrate -n onboardloop --ignore-not-found   # a finished job cannot be changed
kubectl apply -k deploy/k8s/overlays/server
kubectl wait --for=condition=complete job/migrate -n onboardloop --timeout=180s
kubectl rollout status deployment/api deployment/worker deployment/web -n onboardloop
```

## Try it on your own computer

Turn on Kubernetes in Docker Desktop, run `docker compose build`, create
`overlays/local/secrets.env`, then:

```bash
kubectl apply -k deploy/k8s/overlays/local
kubectl port-forward -n onboardloop service/web 8081:80
```

## Not set up yet

- **Backups.** The database lives on one disk. Add a daily copy to another machine before storing real data.
- **Uploaded files.** Storage for documents is added with the upload feature.
