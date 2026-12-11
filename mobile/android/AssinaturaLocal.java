import com.google.gson.Gson;
import com.google.gson.GsonBuilder;
import java.util.Properties;
import java.util.Locale;
import java.util.regex.Pattern;
import java.nio.charset.StandardCharsets;
import java.nio.file.StandardCopyOption;
import java.io.Console;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.nio.channels.FileChannel;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.security.DigestInputStream;
import java.security.KeyStore;
import java.security.MessageDigest;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HexFormat;
import java.util.List;

class AssinaturaLocal {
    private static final String ALIAS = "callmed-site";
    private static final String SENHA = "CALLMED_KEYSTORE_PASSWORD";
    private static final boolean WINDOWS = System.getProperty("os.name").startsWith("Windows");

    public static void main(String[] args) {
        try {
            executar(args.length == 1 && "--trocar-certificado".equals(args[0]));
        } catch (Exception e) {
            System.err.println("Falha: " + e.getMessage());
            System.exit(1);
        }
    }

    private static void executar(boolean trocar) throws Exception {
        Console console = System.console();
        if (console == null) throw new IOException("Abra ASSINAR-CALLMED.bat em uma janela de terminal.");
        Path android = Path.of("").toAbsolutePath();
        if (!Files.isRegularFile(android.resolve("settings.gradle"))) throw new IOException("Abra o assinador na raiz do projeto.");
        Path pasta = Path.of(System.getProperty("user.home"), ".callmed", "assinatura");
        Files.createDirectories(pasta);
        Path chave = pasta.resolve(ALIAS + ".p12");
        try (var canal = FileChannel.open(pasta.resolve(".lock"), StandardOpenOption.CREATE, StandardOpenOption.WRITE);
             var trava = canal.tryLock()) {
            if (trava == null) throw new IOException("Ja existe uma assinatura em andamento neste computador.");
            boolean nova = !Files.exists(chave);
            if (trocar && !"TROCAR".equals(console.readLine("A troca exige reinstalar o app. Digite TROCAR para confirmar: "))) throw new IOException("Operacao cancelada.");
            if (nova && !trocar) {
                Path publicado = android.resolve("../../src/CallMed.Web/App_Data/Aplicativo/CallMed.apk").normalize();
                if (!HASH_ANTIGO.equals(hash(publicado))) {
                    throw new IOException("Este projeto ja usa outro APK. Restaure sua copia de " + chave + " antes de continuar.");
                }
            }
            System.out.println("Chave de assinatura: " + chave);
            System.out.println(nova ? "Crie uma senha para a nova chave e guarde-a no seu gerenciador de senhas." : "Usando a chave que ja existe neste computador.");
            char[] senha = console.readPassword(nova ? "Nova senha (6 ou mais caracteres ASCII): " : "Senha da chave: ");
            if (senha == null) throw new IOException("Operacao cancelada.");
            try {
                if (nova) {
                    if (senha.length < 6 || senha[0] == ' ' || senha[senha.length-1] == ' ')
                        throw new IOException("Use ao menos 6 caracteres, sem espaco nas pontas.");
                    for (char c : senha) if (c < 32 || c > 126) throw new IOException("Use letras sem acentos, numeros ou simbolos ASCII.");
                    char[] repetida = console.readPassword("Repita a senha: ");
                    boolean igual = Arrays.equals(senha, repetida);
                    if (repetida != null) Arrays.fill(repetida, '\0');
                    if (!igual) throw new IOException("As senhas diferem. Abra o assinador novamente.");
                    criarChave(chave, senha);
                    System.out.println("Chave criada. Faca uma copia de seguranca do arquivo .p12 fora deste computador.");
                }
                var ks = KeyStore.getInstance("PKCS12");
                try (InputStream in = Files.newInputStream(chave)) { ks.load(in, senha); }
                if (!ks.isKeyEntry(ALIAS)) throw new IOException("O arquivo nao contem o alias " + ALIAS + ".");
                String certificado = HexFormat.of().formatHex(MessageDigest.getInstance("SHA-256").digest(ks.getCertificate(ALIAS).getEncoded()));
                System.out.println("Certificado SHA-256: " + certificado);
                preparar(android, chave, certificado, senha, trocar);
            } finally {
                Arrays.fill(senha, '\0');
            }
        }
    }

    private static final String HASH_ANTIGO = "47a71fd059483e3d78c8c2901eb696e9b24d0d663e7b28c67d3c1dd14b7d8051";
    private static final String HASH_CANDIDATO = "28a328d8fb8c03b5f956ead86e08a5e1c4e8ddae9ac2d93a02117c5d8c18c7da";
    private static final String CERT_ANTIGO = "6956047a37a106c8ba2e357baf6f82fe25ea4a1e901a903e4f551adb853d6d30";
    private static final Gson JSON = new GsonBuilder().setPrettyPrinting().create();
    private record Release(String versao, int versionCode, String androidMinimo, long tamanhoBytes,
                           String sha256, Integer reinstalarAteVersionCode, String sha256Candidato) {
        boolean atual() {
            return versionCode == 5415 && "54.1.5".equals(versao) && "8.0".equals(androidMinimo) &&
                Integer.valueOf(5000).equals(reinstalarAteVersionCode) && HASH_CANDIDATO.equals(sha256Candidato);
        }
    }

    private static String hash(Path arquivo) throws Exception {
        var digest = MessageDigest.getInstance("SHA-256");
        try (var in = new DigestInputStream(Files.newInputStream(arquivo), digest)) {
            in.transferTo(OutputStream.nullOutputStream());
        }
        return HexFormat.of().formatHex(digest.digest());
    }

    private static Path ferramentas(Path android) throws IOException {
        List<Path> raizes = new ArrayList<>();
        Path local = android.resolve("local.properties");
        if (Files.isRegularFile(local)) {
            var props = new Properties();
            try (var in = Files.newInputStream(local)) { props.load(in); }
            if (props.getProperty("sdk.dir") != null) raizes.add(android.resolve(props.getProperty("sdk.dir")));
        }
        for (String nome : List.of("ANDROID_HOME", "ANDROID_SDK_ROOT")) {
            String valor = System.getenv(nome);
            if (valor != null && !valor.isBlank()) raizes.add(Path.of(valor));
        }
        String localApp = System.getenv("LOCALAPPDATA");
        if (localApp != null) raizes.add(Path.of(localApp, "Android", "Sdk"));
        for (Path raiz : raizes) {
            Path dir = raiz.resolve("build-tools/36.0.0");
            if (Files.isRegularFile(dir.resolve("lib/apksigner.jar")) && Files.isRegularFile(dir.resolve(WINDOWS ? "aapt.exe" : "aapt"))) return dir;
        }
        throw new IOException("Instale Android SDK Build-Tools 36.0.0 pelo SDK Manager ou indique o SDK em ANDROID_HOME.");
    }

    private static String rodar(ProcessBuilder cmd, String etapa) throws Exception {
        var p = cmd.redirectErrorStream(true).start();
        String saida;
        try (var in = p.getInputStream()) { saida = new String(in.readAllBytes(), StandardCharsets.UTF_8); }
        if (p.waitFor() != 0) throw new IOException(etapa + " falhou. " + saida.strip());
        return saida;
    }

    private static ProcessBuilder signer(Path sdk, String... opcoes) {
        var cmd = new ArrayList<>(List.of(Path.of(System.getProperty("java.home"), "bin",
            WINDOWS ? "java.exe" : "java").toString(), "-jar", sdk.resolve("lib/apksigner.jar").toString()));
        cmd.addAll(List.of(opcoes));
        return new ProcessBuilder(cmd);
    }

    private static void certificado(Path sdk, Path apk, String esperado) throws Exception {
        String info = rodar(signer(sdk, "verify", "--print-certs", apk.toString()), "Verificacao do certificado");
        var digests = Pattern.compile("(?im)^Signer #\\d+ certificate SHA-256 digest: ([0-9a-f]{64})\\s*$")
                .matcher(info).results().map(m -> m.group(1).toLowerCase(Locale.ROOT)).toList();
        if (!digests.equals(List.of(esperado))) throw new IOException("O certificado do APK nao corresponde a assinatura esperada.");
    }

    private static void conferirPacote(Path sdk, Path apk, String versao, int codigo) throws Exception {
        String info = rodar(new ProcessBuilder(sdk.resolve(WINDOWS ? "aapt.exe" : "aapt").toString(),
                "dump", "badging", apk.toString()), "Leitura do pacote Android");
        String pacote = info.lines().filter(l -> l.startsWith("package: ")).findFirst().orElse("");
        if (!pacote.contains(" name='com.callmed.app'") || !pacote.contains(" versionCode='" + codigo + "'") ||
                !pacote.contains(" versionName='" + versao + "'") || info.lines().noneMatch(l -> l.strip().equals("sdkVersion:'26'")))
            throw new IOException("O pacote esperado e com.callmed.app " + versao + " (" + codigo + "), Android 8.0 ou superior.");
    }

    private static Release lerPar(Path apk, Path manifesto) throws Exception {
        var r = JSON.fromJson(Files.readString(manifesto), Release.class);
        if (r == null || r.tamanhoBytes() != Files.size(apk) || !hash(apk).equals(r.sha256()))
            throw new IOException("O APK do site e release.json divergem. Restaure os dois da mesma entrega.");
        return r;
    }

    private static void conferirAnterior(Path sdk, Path apk, Release anterior, String cert) throws Exception {
        if (anterior.versionCode() == 5000 && "50.0.0".equals(anterior.versao()) && HASH_ANTIGO.equals(anterior.sha256())) {
            certificado(sdk, apk, CERT_ANTIGO);
            return;
        }
        if (anterior.versionCode() == 5414 && "54.1.4".equals(anterior.versao()) &&
                "771718ab4258bd0937cae9f2785f6ad284e14856dc7292d861cd4edaef6d04b5".equals(anterior.sha256Candidato())) {
            certificado(sdk, apk, cert);
            conferirPacote(sdk, apk, "54.1.4", 5414);
            return;
        }
        throw new IOException("Confira o APK e o manifesto da versao anterior (50.0.0 ou 54.1.4).");
    }

    private static void substituir(Path origem, Path destino) throws IOException {
        Files.move(origem, destino, StandardCopyOption.ATOMIC_MOVE, StandardCopyOption.REPLACE_EXISTING);
    }

    private static void preparar(Path android, Path chave, String cert, char[] senha, boolean trocar) throws Exception {
        Path candidato = android.resolve("precompilado/CallMed-54.1.5-sem-assinatura.apk");
        if (!HASH_CANDIDATO.equals(hash(candidato))) throw new IOException("O APK precompilado diverge do original da R9.3.17.");
        Path sdk = ferramentas(android);
        Path site = android.resolve("../../src/CallMed.Web/App_Data/Aplicativo").normalize();
        Path apk = site.resolve("CallMed.apk"), manifesto = site.resolve("release.json");
        Path etapa = site.resolveSibling(".callmed-assinando-5415");
        Files.createDirectories(etapa);
        Path novo = etapa.resolve("novo.apk"), novoJson = etapa.resolve("novo.json"), backup = etapa.resolve("anterior.apk");

        // Uma interrupcao depois do primeiro renome pode deixar apenas o manifesto pendente.
        if (Files.exists(novoJson) && Files.exists(backup) && !Files.exists(novo)) {
            var pendente = lerPar(apk, novoJson);
            if (trocar) { lerPar(backup, manifesto); rodar(signer(sdk, "verify", backup.toString()), "Verificacao do backup"); }
            else conferirAnterior(sdk, backup, lerPar(backup, manifesto), cert);
            if (!pendente.atual())
                throw new IOException("Confira a operacao interrompida em " + etapa);
            certificado(sdk, apk, cert);
            conferirPacote(sdk, apk, "54.1.5", 5415);
            substituir(novoJson, manifesto);
        }
        var anterior = lerPar(apk, manifesto);
        if (!anterior.atual() || trocar) {
            if (trocar) {
                if (anterior.versionCode() == 5000) conferirAnterior(sdk, apk, anterior, cert);
                else if (anterior.versionCode() == 5414 || anterior.atual()) {
                    rodar(signer(sdk, "verify", apk.toString()), "Verificacao do APK anterior");
                    conferirPacote(sdk, apk, anterior.versao(), anterior.versionCode());
                } else throw new IOException("Versao anterior nao reconhecida.");
                Path copia = Files.createTempDirectory(chave.getParent(), "apk-anterior-");
                Files.copy(apk, copia.resolve("CallMed.apk"));
                Files.copy(manifesto, copia.resolve("release.json"));
                System.out.println("Backup do APK anterior: " + copia);
            } else conferirAnterior(sdk, apk, anterior, cert);
            Files.deleteIfExists(novo);
            var cmd = signer(sdk, "sign", "--v4-signing-enabled", "false", "--ks", chave.toString(),
                  "--ks-key-alias", ALIAS, "--ks-pass", "env:" + SENHA, "--key-pass", "env:" + SENHA,
                  "--out", novo.toString(), candidato.toString());
            cmd.environment().put(SENHA, new String(senha));
            rodar(cmd, "Assinatura");
            certificado(sdk, novo, cert);
            conferirPacote(sdk, novo, "54.1.5", 5415);
            var r = new Release("54.1.5", 5415, "8.0", Files.size(novo), hash(novo), 5000, HASH_CANDIDATO);
            Files.writeString(novoJson, JSON.toJson(r) + "\n");
            Files.copy(apk, backup, StandardCopyOption.REPLACE_EXISTING);
            substituir(novo, apk);
            try { substituir(novoJson, manifesto); }
            catch (IOException e) { substituir(backup, apk); throw e; }
        }
        if (!lerPar(apk, manifesto).atual()) throw new IOException("Falha ao conferir a versao preparada.");
        certificado(sdk, apk, cert);
        conferirPacote(sdk, apk, "54.1.5", 5415);
        Files.deleteIfExists(backup);
        Files.deleteIfExists(novoJson);
        Files.deleteIfExists(novo);
        Files.delete(etapa);
        if (trocar) {
            Path links = android.resolve("../../src/CallMed.Web/wwwroot/.well-known/assetlinks.json").normalize();
            var dados = com.google.gson.JsonParser.parseString(Files.readString(links)).getAsJsonArray();
            String fingerprint = cert.toUpperCase(Locale.ROOT).replaceAll("(..)(?!$)", "$1:");
            for (var item : dados) {
                var alvo = item.getAsJsonObject().getAsJsonObject("target");
                if (alvo != null && "com.callmed.app".equals(alvo.get("package_name").getAsString())) {
                    var lista = alvo.getAsJsonArray("sha256_cert_fingerprints");
                    if (!lista.contains(new com.google.gson.JsonPrimitive(fingerprint))) lista.add(fingerprint);
                }
            }
            Path tmpLinks = Files.createTempFile(links.getParent(), "assetlinks-", ".tmp");
            Files.writeString(tmpLinks, JSON.toJson(dados) + "\n");
            substituir(tmpLinks, links);
        }
        System.out.println("APK 54.1.5 ASSINADO E VERIFICADO");
        System.out.println("Arquivos para o site: " + site);
    }

    private static void criarChave(Path chave, char[] senha) throws Exception {
        Path tmp = Files.createTempDirectory(chave.getParent(), "geracao-");
        Path provisoria = tmp.resolve("nova.p12");
        try {
            String keytool = Path.of(System.getProperty("java.home"), "bin", WINDOWS ? "keytool.exe" : "keytool").toString();
            var cmd = new ProcessBuilder(keytool, "-genkeypair", "-storetype", "PKCS12", "-keystore", provisoria.toString(),
                "-storepass:env", SENHA, "-alias", ALIAS, "-keyalg", "RSA", "-keysize", "3072",
                "-sigalg", "SHA256withRSA", "-validity", "10000", "-dname", "CN=CallMed, O=Ouroboros Dev, C=BR").inheritIO();
            cmd.environment().put(SENHA, new String(senha));
            if (cmd.start().waitFor() != 0) throw new IOException("O keytool nao conseguiu criar a chave.");
            Files.move(provisoria, chave);
        } finally {
            Files.deleteIfExists(provisoria);
            Files.deleteIfExists(tmp);
        }
    }
}
