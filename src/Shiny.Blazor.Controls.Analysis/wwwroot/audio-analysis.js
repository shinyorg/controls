// Shiny Blazor audio analysis and filters: an AudioWorklet that taps a playing <audio>/<video> (or a MediaStream, the
// camera's microphone), downmixes to mono, downsamples to the analyzer's rate and posts ~100 ms Float32 chunks to
// .NET; and the audio filter chain (the browser's version of the built-in IAudioFilters — BiquadFilterNode, GainNode,
// DynamicsCompressorNode and a noise gate worklet) that sits between the source and both the speakers and the tap.
//
// ⚠️ createMediaElementSource is one-way: once an element is routed through Web Audio it plays only through its
// AudioContext, for the element's lifetime. So the graph is built on first use and kept (the element still plays
// normally through ctx.destination); stopping only detaches the tap.
// ⚠️ Cross-origin media without CORS headers is delivered to Web Audio as silence. Serve it with
// Access-Control-Allow-Origin and set crossorigin="anonymous" on the element.

const graphs = new WeakMap();   // element -> { ctx, source, chain, tap, sink, onSeeking, onPlay }
const streams = new Map();      // key -> { ctx, source, chain, tap, sink }
const recordings = new Map();   // key -> { ctx, source, chain, destination }

const processor = `
class ShinyPcmTap extends AudioWorkletProcessor {
    constructor(options) {
        super();
        this.target = options.processorOptions.rate;
        this.ratio = sampleRate / this.target;
        this.acc = 0; this.sum = 0; this.n = 0;
        this.buf = new Float32Array(Math.max(1, Math.round(this.target * 0.1)));
        this.len = 0;
        this.on = true;
        this.port.onmessage = e => { if (e.data === 'stop') this.on = false; };
    }
    process(inputs) {
        if (!this.on) return false;
        const input = inputs[0];
        if (!input || input.length === 0) return true;
        const channels = input.length, frames = input[0].length;
        for (let i = 0; i < frames; i++) {
            let s = 0;
            for (let c = 0; c < channels; c++) s += input[c][i];
            this.sum += s / channels; this.n++; this.acc += 1;
            if (this.acc >= this.ratio) {
                this.buf[this.len++] = this.sum / this.n;
                this.sum = 0; this.n = 0; this.acc -= this.ratio;
                if (this.len === this.buf.length) {
                    this.port.postMessage(this.buf.slice(0));
                    this.len = 0;
                }
            }
        }
        return true;
    }
}
registerProcessor('shiny-pcm-tap', ShinyPcmTap);

// The noise gate of NoiseGateFilter (Shiny.Controls.Analysis) — the same detector, hold and smoothing.
class ShinyNoiseGate extends AudioWorkletProcessor {
    constructor(options) {
        super();
        this.level = 0; this.hold = 0; this.gain = -1;
        this.configure(options.processorOptions);
        this.port.onmessage = e => this.configure(e.data);
    }
    configure(o) {
        const coef = s => s <= 0 ? 0 : Math.exp(-1 / (s * sampleRate));
        this.threshold = Math.pow(10, o.threshold / 20);
        this.floor = Math.pow(10, Math.min(0, o.range) / 20);
        this.release = coef(0.02);
        this.open = coef(o.attack / 6.9);
        this.close = coef(o.release / 6.9);
        this.holdSamples = Math.floor(o.hold * sampleRate);
        if (this.gain < 0) this.gain = this.floor;
    }
    process(inputs, outputs) {
        const input = inputs[0], output = outputs[0];
        if (!input || input.length === 0) return true;
        const frames = input[0].length, channels = Math.min(input.length, output.length);
        let level = this.level, gain = this.gain, hold = this.hold;
        for (let i = 0; i < frames; i++) {
            let peak = 0;
            for (let c = 0; c < channels; c++) peak = Math.max(peak, Math.abs(input[c][i]));
            level = peak > level ? peak : this.release * level + (1 - this.release) * peak;
            let target;
            if (level >= this.threshold) { hold = this.holdSamples; target = 1; }
            else if (hold > 0) { hold--; target = 1; }
            else target = this.floor;
            const k = target > gain ? this.open : this.close;
            gain = k * gain + (1 - k) * target;
            for (let c = 0; c < channels; c++) output[c][i] = input[c][i] * gain;
        }
        this.level = level; this.gain = gain; this.hold = hold;
        return true;
    }
}
registerProcessor('shiny-noise-gate', ShinyNoiseGate);
`;

const moduleUrl = URL.createObjectURL(new Blob([processor], { type: 'application/javascript' }));
const loaded = new WeakSet();

async function ensureModule(ctx) {
    if (loaded.has(ctx)) return;
    await ctx.audioWorklet.addModule(moduleUrl);
    loaded.add(ctx);
}

// ── filter chain ────────────────────────────────────────────────────────────────────────────

const clamp = (v, lo, hi) => Math.min(hi, Math.max(lo, v));
const dbToGain = db => Math.pow(10, db / 20);

function setParam(ctx, param, value) {
    // a short glide, so a slider dragged while playing doesn't click
    param.setTargetAtTime(value, ctx.currentTime, 0.01);
}

function createNode(ctx, spec) {
    switch (spec.type) {
        case 'biquad': {
            const node = ctx.createBiquadFilter();
            node.type = spec.kind;
            return { in: node, out: node, node };
        }
        case 'gain': {
            const node = ctx.createGain();
            return { in: node, out: node, node };
        }
        case 'compressor': {
            const node = ctx.createDynamicsCompressor();
            const makeup = ctx.createGain();
            node.connect(makeup);
            return { in: node, out: makeup, node, makeup };
        }
        case 'gate': {
            const node = new AudioWorkletNode(ctx, 'shiny-noise-gate', { processorOptions: spec });
            return { in: node, out: node, node };
        }
    }
    return null;
}

function updateNode(ctx, n, spec) {
    switch (spec.type) {
        case 'biquad':
            setParam(ctx, n.node.frequency, clamp(spec.frequency, 10, ctx.sampleRate / 2));
            setParam(ctx, n.node.Q, spec.q);
            setParam(ctx, n.node.gain, spec.gain);
            break;
        case 'gain':
            setParam(ctx, n.node.gain, dbToGain(spec.gain));
            break;
        case 'compressor':
            setParam(ctx, n.node.threshold, clamp(spec.threshold, -100, 0));
            setParam(ctx, n.node.knee, clamp(spec.knee, 0, 40));
            setParam(ctx, n.node.ratio, clamp(spec.ratio, 1, 20));
            setParam(ctx, n.node.attack, clamp(spec.attack, 0, 1));
            setParam(ctx, n.node.release, clamp(spec.release, 0, 1));
            setParam(ctx, n.makeup.gain, dbToGain(spec.gain));
            break;
        case 'gate':
            n.node.port.postMessage(spec);
            break;
    }
}

function createChain(ctx) {
    const input = ctx.createGain();
    const output = ctx.createGain();
    input.connect(output);
    return { ctx, input, output, nodes: [], signature: '' };
}

// Make the chain match `specs`: the same shape updates its parameters in place (no gap in the sound); a different
// shape is rebuilt.
function applyChain(chain, specs) {
    specs = (specs || []).filter(s => s && ['biquad', 'gain', 'compressor', 'gate'].includes(s.type));
    const signature = specs.map(s => `${s.type}:${s.kind || ''}`).join('|');
    if (signature !== chain.signature) {
        try { chain.input.disconnect(); } catch { }
        for (const n of chain.nodes) { try { n.out.disconnect(); } catch { } }
        chain.nodes = specs.map(s => createNode(chain.ctx, s));
        let previous = chain.input;
        for (const n of chain.nodes) { previous.connect(n.in); previous = n.out; }
        previous.connect(chain.output);
        chain.signature = signature;
    }
    specs.forEach((s, i) => updateNode(chain.ctx, chain.nodes[i], s));
}

function createTap(ctx, source, rate, onChunk) {
    const tap = new AudioWorkletNode(ctx, 'shiny-pcm-tap', { processorOptions: { rate } });
    // a worklet is only pulled while it reaches the destination; a muted gain keeps it running without sound
    const sink = ctx.createGain();
    sink.gain.value = 0;
    source.connect(tap);
    tap.connect(sink);
    sink.connect(ctx.destination);
    tap.port.onmessage = e => onChunk(e.data);
    return { tap, sink };
}

function releaseTap(g) {
    if (!g.tap) return;
    try { g.tap.port.postMessage('stop'); } catch { }
    try { (g.chain ? g.chain.output : g.source).disconnect(g.tap); } catch { }
    try { g.tap.disconnect(); g.sink.disconnect(); } catch { }
    g.tap = null; g.sink = null;
}

// The element's Web Audio graph, built on first use: source -> filter chain -> speakers (and the tap).
async function mediaGraph(media) {
    let g = graphs.get(media);
    if (!g) {
        const ctx = new AudioContext();
        const source = ctx.createMediaElementSource(media);
        const chain = createChain(ctx);
        source.connect(chain.input);
        chain.output.connect(ctx.destination);
        g = { ctx, source, chain, tap: null, sink: null };
        // autoplay policy: a context created outside a gesture starts suspended; playing is the gesture
        g.onPlay = () => { if (ctx.state === 'suspended') ctx.resume().catch(() => { }); };
        media.addEventListener('play', g.onPlay);
        graphs.set(media, g);
    }
    await ensureModule(g.ctx);
    return g;
}

// Filter what a media element plays (an empty list = none). An empty list for an element never routed through Web
// Audio leaves it alone, so an element with no filters and no analyzer keeps the browser's own audio path.
export async function setMediaFilters(media, specs) {
    if ((!specs || specs.length === 0) && !graphs.has(media)) return;
    const g = await mediaGraph(media);
    applyChain(g.chain, specs);
    if (!media.paused && g.ctx.state === 'suspended') g.ctx.resume().catch(() => { });
}

// Tap a playing media element. Chunks go to dotnet.OnAudio(bytes, rate, position); seeks to dotnet.OnAudioSeek(position).
export async function startMedia(media, dotnet, rate) {
    const g = await mediaGraph(media);
    releaseTap(g);

    const { tap, sink } = createTap(g.ctx, g.chain.output, rate, chunk => {
        const position = Math.max(0, media.currentTime - chunk.length / rate);
        dotnet.invokeMethodAsync('OnAudio', new Uint8Array(chunk.buffer), rate, position).catch(() => { });
    });
    g.tap = tap; g.sink = sink;

    if (g.onSeeking) media.removeEventListener('seeking', g.onSeeking);
    g.onSeeking = () => dotnet.invokeMethodAsync('OnAudioSeek', media.currentTime).catch(() => { });
    media.addEventListener('seeking', g.onSeeking);

    if (!media.paused && g.ctx.state === 'suspended') g.ctx.resume().catch(() => { });
}

export function stopMedia(media) {
    const g = graphs.get(media);
    if (!g) return;
    releaseTap(g);
    if (g.onSeeking) {
        media.removeEventListener('seeking', g.onSeeking);
        g.onSeeking = null;
    }
}

// Tap a MediaStream (the camera's microphone), through `specs` filters first. It is not played back — that would echo.
export async function startStream(key, stream, dotnet, rate, specs) {
    stopStream(key);
    const ctx = new AudioContext();
    await ensureModule(ctx);
    const source = ctx.createMediaStreamSource(stream);
    const chain = createChain(ctx);
    source.connect(chain.input);
    applyChain(chain, specs);
    const started = performance.now();
    const { tap, sink } = createTap(ctx, chain.output, rate, chunk => {
        const position = Math.max(0, (performance.now() - started) / 1000 - chunk.length / rate);
        dotnet.invokeMethodAsync('OnAudio', new Uint8Array(chunk.buffer), rate, position).catch(() => { });
    });
    streams.set(key, { ctx, source, chain, tap, sink });
    if (ctx.state === 'suspended') ctx.resume().catch(() => { });
}

// Change the filters on a tapped stream (startStream / startMicrophone).
export function setStreamFilters(key, specs) {
    const g = streams.get(key);
    if (g) applyChain(g.chain, specs);
}

// A filtered copy of `stream`'s audio for a MediaRecorder: its audio tracks run through `specs` into a
// MediaStreamAudioDestinationNode, whose stream is returned (null when there is no audio track). Close with
// closeFilteredStream(key); change with setFilteredStreamFilters(key, specs).
export async function createFilteredStream(key, stream, specs) {
    closeFilteredStream(key);
    if (!stream || stream.getAudioTracks().length === 0) return null;
    const ctx = new AudioContext();
    await ensureModule(ctx);
    const source = ctx.createMediaStreamSource(stream);
    const chain = createChain(ctx);
    const destination = ctx.createMediaStreamDestination();
    source.connect(chain.input);
    chain.output.connect(destination);
    applyChain(chain, specs);
    recordings.set(key, { ctx, source, chain, destination });
    if (ctx.state === 'suspended') await ctx.resume().catch(() => { });
    return destination.stream;
}

export function setFilteredStreamFilters(key, specs) {
    const g = recordings.get(key);
    if (g) applyChain(g.chain, specs);
}

export function closeFilteredStream(key) {
    const g = recordings.get(key);
    if (!g) return;
    try { g.source.disconnect(); } catch { }
    g.ctx.close().catch(() => { });
    recordings.delete(key);
}

export function stopStream(key) {
    const g = streams.get(key);
    if (!g) return;
    releaseTap(g);
    try { g.source.disconnect(); } catch { }
    g.ctx.close().catch(() => { });
    g.owned?.getTracks().forEach(t => t.stop());
    streams.delete(key);
}

// Open the microphone and tap it (the camera's audio analyzer), through `specs` filters. Resolves false when
// permission is refused.
export async function startMicrophone(key, dotnet, rate, specs) {
    let stream;
    try {
        stream = await navigator.mediaDevices.getUserMedia({ audio: { echoCancellation: false, noiseSuppression: false, autoGainControl: true } });
    }
    catch {
        return false;
    }
    await startStream(key, stream, dotnet, rate, specs);
    const g = streams.get(key);
    if (g) g.owned = stream;
    return true;
}

// Decode a whole source ahead of playback: fetch, decode, resample to mono `rate`, and send 10 s chunks to
// dotnet.OnSourceAudio(bytes, rate, position), then dotnet.OnSourceAudioEnd(ok). Needs the media to be fetchable
// (same origin, or CORS).
export async function decodeSource(url, dotnet, rate) {
    let ok = false;
    try {
        const response = await fetch(url);
        if (!response.ok) throw new Error(`HTTP ${response.status}`);
        const encoded = await response.arrayBuffer();
        const decoder = new OfflineAudioContext(1, 1, 44100);
        const decoded = await decoder.decodeAudioData(encoded);

        const length = Math.ceil(decoded.duration * rate);
        const offline = new OfflineAudioContext(1, Math.max(1, length), rate);
        const source = offline.createBufferSource();
        source.buffer = decoded;
        source.connect(offline.destination);
        source.start();
        const rendered = await offline.startRendering();
        const samples = rendered.getChannelData(0);

        const chunk = rate * 10;
        for (let i = 0; i < samples.length; i += chunk) {
            const part = samples.slice(i, Math.min(samples.length, i + chunk));
            await dotnet.invokeMethodAsync('OnSourceAudio', new Uint8Array(part.buffer), rate, i / rate);
        }
        ok = samples.length > 0;
    }
    catch {
        ok = false;
    }
    await dotnet.invokeMethodAsync('OnSourceAudioEnd', ok).catch(() => { });
}
