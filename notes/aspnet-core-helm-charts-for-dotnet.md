# Helm Charts for .NET Apps on Kubernetes

Helm is the package manager for Kubernetes: a Helm chart is a templated bundle of Kubernetes manifests plus a values file that parameterises them. Instead of maintaining near-identical YAML copies per environment, you write the manifests once with placeholders and supply different values for dev, staging, and production.

## Chart Structure

```
myapi/
  Chart.yaml        # name, version, appVersion, description
  values.yaml       # default values for the templates
  templates/
    deployment.yaml
    service.yaml
    ingress.yaml
    _helpers.tpl    # reusable template snippets
  charts/           # subchart dependencies (optional)
```

`Chart.yaml` carries two versions that are easy to confuse: `version` is the chart's own version, `appVersion` is the version of the application it deploys. Bump the chart version whenever templates or defaults change; the image tag usually comes from values so CI can set it per build.

## Templating a .NET Deployment

Templates are Go templates. A minimal Deployment for an ASP.NET Core container:

```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: {{ .Release.Name }}-myapi
spec:
  replicas: {{ .Values.replicaCount }}
  selector:
    matchLabels: { app: myapi }
  template:
    metadata:
      labels: { app: myapi }
    spec:
      containers:
        - name: myapi
          image: "{{ .Values.image.repository }}:{{ .Values.image.tag }}"
          ports:
            - containerPort: 8080
          env:
            - name: ASPNETCORE_ENVIRONMENT
              value: {{ .Values.environment }}
          readinessProbe:
            httpGet: { path: /health/ready, port: 8080 }
          resources:
            requests: { cpu: "250m", memory: "256Mi" }
            limits:   { cpu: "1000m", memory: "512Mi" }
```

A Service exposes the pods inside the cluster, and an Ingress routes external HTTP traffic to the Service, with the host name coming from values. The port matters: since .NET 8, the official ASP.NET Core container images listen on port 8080 by default, not 80, so the Service `targetPort` and probes must match 8080 (or whatever `ASPNETCORE_HTTP_PORTS` is set to).

## Values per Environment

`values.yaml` holds sensible defaults; each environment overrides what differs:

```yaml
replicaCount: 3
environment: Production
image:
  tag: "1.4.2"
ingress:
  host: api.example.com
```

Deploying is one idempotent command — install if absent, upgrade if present:

```bash
helm upgrade --install myapi ./myapi -f values-prod.yaml \
  --set image.tag=1.4.2 --namespace production
```

Helm records each deployment as a numbered revision of the release, so `helm rollback myapi 3` returns to a previous revision's manifests, and `helm history myapi` shows what was deployed when. Always render before applying in CI: `helm template` prints the final YAML for review, and `helm lint` catches basic chart errors.

## Pitfalls

- **Over-templating:** making every field a value turns the chart into a second, worse YAML language. Template what genuinely varies per environment (replicas, image tag, host, resources); hard-code the rest.
- **Mutable image tags:** deploying `latest` makes rollbacks and audits meaningless. Pin an immutable tag or digest per build and pass it via values.
- **Secrets in values files:** values files get committed to Git, so they must never contain real secrets. Reference Kubernetes Secrets created by a sealed-secrets or external-secrets mechanism instead.
- **Selector label changes:** Deployment selectors are immutable; templating labels that later change will make upgrades fail. Keep selector labels stable and minimal.
- **Skipping the render check:** a chart that lints can still render nonsense for a specific values combination. Diff the rendered output in pull requests.

## Key Takeaways

- A chart = `Chart.yaml` + `values.yaml` + templated manifests; environments differ by values, not by copied YAML.
- `helm upgrade --install` deploys idempotently and keeps revision history for rollback.
- Match ports to the .NET container defaults (8080 since .NET 8) in Service, Ingress, and probes.
- Template only what varies, pin immutable image tags, and keep secrets out of values files.
