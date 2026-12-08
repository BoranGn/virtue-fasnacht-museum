# vitrivr Backend

This guide installs vitrivr Engine and the Python Descriptor Server outside this repository. It follows the official [vitrivr Engine Getting Started guide](https://github.com/vitrivr/vitrivr-engine/wiki/Getting-Started). It also adds the configuration, descriptor service and media layout for the Fasnacht Museum. The configuration files in `tools/vitrivr/` are copied into the cloned repositories.

## Tested development environment

| Component | Version |
|---|---|
| Operating system | Ubuntu |
| Java | 21 |
| vitrivr Engine | 0.1.11 |
| Python | 3.12.3 |
| PyTorch | 2.6.0 |
| Torchvision | 0.21.0 |
| NumPy | 1.26.4 |
| Transformers | 4.49.0 |
| OpenCV | 4.10.0.84 |
| Pillow | 10.4.0 |
| PyTesseract | 0.3.10 |
| PostgreSQL | With pgvector |

Throughout this guide, replace `/<pathToVitrivr>` with the absolute path to the backend installation directory and `/<pathTo>` with the absolute path to this repository.

## File destinations

| Source in `tools/vitrivr/` | Destination |
|---|---|
| `configs/config-schema.json` | `vitrivr-engine/fasnacht/config/config-schema.json` |
| `configs/mesh-ingest.json` | `vitrivr-engine/fasnacht/config/mesh-ingest.json` |
| `configs/image-ingest.json` | `vitrivr-engine/fasnacht/config/image-ingest.json` |
| `configs/video-ingest.json` | `vitrivr-engine/fasnacht/config/video-ingest.json` |
| `descriptor-server/requirements.txt` | `vitrivr-python-descriptor-server/requirements.txt` |

## 1. Clone and install

```bash
mkdir -p /<pathToVitrivr>
cd /<pathToVitrivr>

git clone https://github.com/vitrivr/vitrivr-engine.git
git clone https://github.com/vitrivr/vitrivr-python-descriptor-server.git
```

Download the vitrivr Engine 0.1.11 server distribution and extract it into the `vitrivr-engine/` directory.

The server executable is located at:

```text
vitrivr-engine/vitrivr-engine-server-0.1.11/bin/vitrivr-engine-server
```

The tested setup uses the prebuilt server distribution rather than building vitrivr Engine from source.

## 2. Prepare the Descriptor Server

Copy the requirements file:

```bash
cp /<pathTo>/tools/vitrivr/descriptor-server/requirements.txt \
  /<pathToVitrivr>/vitrivr-python-descriptor-server/requirements.txt
```

Create a Python virtual environment and install the dependencies:

```bash
cd /<pathToVitrivr>/vitrivr-python-descriptor-server

python3 -m venv features
source features/bin/activate
pip install -r requirements.txt
deactivate
```

The tested Python version is 3.12.3.

Install Tesseract for OCR extraction:

```bash
sudo apt install tesseract-ocr
```

The Python Descriptor Server provides CLIP and OCR descriptor extraction and runs locally on port `8888`.

The installed dependencies can be inspected with:

```bash
source features/bin/activate
python --version
pip freeze
deactivate
```

The tested OpenCLIP installation uses the following Git commit:

```text
43dd80c461b73130df4dedad7f53724e7a0baff5
```

For an identical dependency setup, the installed Python package versions should be recorded using `pip freeze`.

## 3. Configure PostgreSQL

PostgreSQL and pgvector must be installed before configuring the database.

```bash
sudo systemctl enable --now postgresql
sudo -u postgres psql
```

Create a dedicated database user and database for the Fasnacht collection on a new installation:

```sql
CREATE USER vitrivr WITH PASSWORD 'MYPASSWORD';
CREATE DATABASE fasnacht OWNER vitrivr;
\q
```

Activate pgvector in the Fasnacht database:

```bash
sudo -u postgres psql -d fasnacht \
  -c "CREATE EXTENSION IF NOT EXISTS vector;"
```

The database credentials must match the credentials set in `config-schema.json`.

Replace the password placeholder with the actual database password in the server configuration. Do not commit actual database passwords to the repository.

## 4. Copy the configuration

```bash
mkdir -p /<pathToVitrivr>/vitrivr-engine/fasnacht/config

cp /<pathTo>/tools/vitrivr/configs/config-schema.json \
  /<pathToVitrivr>/vitrivr-engine/fasnacht/config/config-schema.json

cp /<pathTo>/tools/vitrivr/configs/mesh-ingest.json \
  /<pathToVitrivr>/vitrivr-engine/fasnacht/config/mesh-ingest.json

cp /<pathTo>/tools/vitrivr/configs/image-ingest.json \
  /<pathToVitrivr>/vitrivr-engine/fasnacht/config/image-ingest.json

cp /<pathTo>/tools/vitrivr/configs/video-ingest.json \
  /<pathToVitrivr>/vitrivr-engine/fasnacht/config/video-ingest.json
```

The Fasnacht schema contains the following features:

| Field | Factory |
|---|---|
| `file` | FileSourceMetadata |
| `clip` | CLIP |
| `ocr` | OpticalCharacterRecognition |
| `time` | TemporalMetadata |
| `video` | VideoSourceMetadata |

The following ingestion pipelines are configured:

| Pipeline | Media type | Features |
|---|---|---|
| `image` | IMAGE | File, CLIP, OCR |
| `video` | VIDEO | File, Video, Time, CLIP |
| `mesh` | MESH | File, CLIP |

The video ingestion pipeline uses a time window of 1000 milliseconds.

## 5. Create the Fasnacht collection

```bash
mkdir -p \
  /<pathToVitrivr>/vitrivr-engine/fasnacht/media/larven \
  /<pathToVitrivr>/vitrivr-engine/fasnacht/media/musik \
  /<pathToVitrivr>/vitrivr-engine/fasnacht/media/traditionen \
  /<pathToVitrivr>/vitrivr-engine/fasnacht/media/explore \
  /<pathToVitrivr>/vitrivr-engine/fasnacht/previews/models \
  /<pathToVitrivr>/vitrivr-engine/fasnacht/previews/images \
  /<pathToVitrivr>/vitrivr-engine/fasnacht/previews/videos
```

Place originals in the matching `fasnacht/media/` directories. The preview directories must exist before ingestion.

The Fasnacht collection is organised by thematic museum rooms rather than media types.

| Directory | Content |
|---|---|
| `larven` | Fasnacht masks and traditional figures |
| `musik` | Musical instruments and performances |
| `traditionen` | Fasnacht traditions |
| `explore` | Additional media for independent exploration |

Images, videos and 3D models can be stored within the same thematic directory. The ingestion pipelines recursively scan the media directory and process files according to their media type.

The `FileSourceMetadata` feature stores the original file paths, which can be used to filter media according to their thematic collection.

The resulting directory structure is:

```text
vitrivr-engine/
├── vitrivr-engine-server-0.1.11/
└── fasnacht/
    ├── config/
    │   ├── config-schema.json
    │   ├── image-ingest.json
    │   ├── video-ingest.json
    │   └── mesh-ingest.json
    ├── media/
    │   ├── larven/
    │   ├── musik/
    │   ├── traditionen/
    │   └── explore/
    └── previews/
        ├── images/
        ├── videos/
        └── models/
```

## 6. Prepare the media

If media preprocessing is required, copy and run the pipeline according to [`../pipeline/README.md`](../pipeline/README.md).

Place the prepared media in the corresponding thematic directories.

## 7. Start and ingest

The Python Descriptor Server, Xvfb and vitrivr Engine are started in separate tmux sessions.

Install tmux if necessary:

```bash
sudo apt install tmux
```

### 7.1 Start the Descriptor Server

```bash
tmux new -s descriptors
```

```bash
cd /<pathToVitrivr>/vitrivr-python-descriptor-server
source features/bin/activate
python main.py
```

Detach from the tmux session using `Ctrl+B`, followed by `D`.

Verify the Descriptor Server:

```bash
curl -f http://localhost:8888/health
```

Expected response:

```json
{"status":"ok"}
```

### 7.2 Start Xvfb

Xvfb provides a virtual display for rendering 3D model previews on a headless server.

Install the required packages:

```bash
sudo apt install xvfb mesa-utils libgl1-mesa-dri
```

Create a dedicated tmux session:

```bash
tmux new -s renderer
```

Start the virtual display:

```bash
Xvfb :1 -screen 0 1280x1024x24 -nolisten tcp
```

Detach from the tmux session using `Ctrl+B`, followed by `D`.

Verify OpenGL support:

```bash
DISPLAY=:1 glxinfo -B
```

In the tested setup, the renderer is `llvmpipe`, which provides CPU-based software rendering.

The vitrivr ExternalRenderer expects display `:1` on Linux.

Xvfb is required for 3D model ingestion and preview generation but not for ordinary CLIP text queries.

### 7.3 Start vitrivr Engine

```bash
tmux new -s vitrivr
```

```bash
cd /<pathToVitrivr>/vitrivr-engine

./vitrivr-engine-server-0.1.11/bin/vitrivr-engine-server \
  ./fasnacht/config/config-schema.json
```

Wait until the vitrivr CLI becomes available.

In the vitrivr Engine tmux window, initialise the schema on a new installation:

```text
v> fasnacht init
```

Run the ingestion pipelines:

```text
v> fasnacht extract -n image
v> fasnacht extract -n video
v> fasnacht extract -n mesh
```

The generated descriptors and metadata are stored in PostgreSQL. Preview files are stored in the corresponding `fasnacht/previews/` directories.

Detach from the tmux session using `Ctrl+B`, followed by `D`.

The vitrivr REST API runs on port `7070`.

Do not repeatedly ingest unchanged media without checking for duplicate entries.

## Verify

Check the running tmux sessions:

```bash
tmux ls

tmux has-session -t descriptors
tmux has-session -t renderer
tmux has-session -t vitrivr
```

Check the required ports:

```bash
ss -ltnp | grep -E '5432|7070|8888'
```

Verify the Descriptor Server and vitrivr Engine:

```bash
curl -f http://localhost:8888/health
curl -f http://localhost:7070/api/schema/list
```

Verify the virtual display:

```bash
DISPLAY=:1 glxinfo -B
```

The schema list should contain the `fasnacht` schema:

```json
{"schemas":["fasnacht"]}
```

## Service overview

| Service | Port / Display |
|---|---|
| PostgreSQL | 5432 |
| vitrivr Engine | 7070 |
| Python Descriptor Server | 8888 |
| Nginx | 9090 |
| Xvfb | :1 |

## Restart and service management

For later starts, first check whether the services are already running:

```bash
tmux ls
```

Attach to existing tmux sessions:

```bash
tmux attach -t descriptors
tmux attach -t renderer
tmux attach -t vitrivr
```

Detach from a session without stopping its running process using `Ctrl+B`, followed by `D`.

To stop a process, attach to its corresponding tmux session and press `Ctrl+C`.

If a service is no longer running, repeat its corresponding startup procedure.

PostgreSQL can be checked using:

```bash
systemctl status postgresql
```

The schema does not need to be initialised again on every restart. Previously ingested media descriptors remain stored in PostgreSQL.

Next, configure media access with [`../nginX/README.md`](../nginX/README.md).

The Nginx document root must point to:

```text
/<pathToVitrivr>/vitrivr-engine/fasnacht/media
```

Nginx serves the original media on port `9090`, while vitrivr Engine handles retrieval requests on port `7070`.
