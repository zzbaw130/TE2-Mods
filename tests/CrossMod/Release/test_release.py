"""Offline Steam uploader checks; every SteamCMD invocation is mocked."""
import contextlib
import importlib.util
import io
import os
import shutil
import subprocess
import unittest
from pathlib import Path
from unittest.mock import patch

REPO = Path(__file__).resolve().parents[3]
WORK = REPO / "work/CrossMod/release-checks"
spec = importlib.util.spec_from_file_location("release", REPO / "release/upload_steam.py")
release = importlib.util.module_from_spec(spec)
spec.loader.exec_module(release)


class ReleaseChecks(unittest.TestCase):
    def setUp(self):
        if WORK.resolve().parent != (REPO / "work/CrossMod").resolve() or WORK.is_symlink():
            raise RuntimeError("Unexpected check workspace")
        if WORK.exists():
            shutil.rmtree(WORK)
        self.root = WORK / "release space"
        self.root.mkdir(parents=True)
        self.create = self.root / "TE2_AutoLoad_Create.vdf"
        self.update = self.root / "TE2_AutoLoad_Update.vdf"
        self.create.write_text('"workshopitem"\n{\n "publishedfileid" "0"\n "title" "TE2 - AutoLoad"\n "description" "Description\n\n\n\n说明"\n}\n', encoding="utf-8")
        self.update.write_text('"workshopitem"\n{\n // user controls update fields\n "publishedfileid" "0"\n "changenote" "本次更新"\n}\n', encoding="utf-8")
        self.output = io.StringIO()
        for manager in (patch.object(release, "ROOT", self.root), patch.object(release, "STEAM_USERNAME", ""),
                        patch.dict(os.environ, {}, clear=True),
                        contextlib.redirect_stdout(self.output), contextlib.redirect_stderr(self.output)):
            manager.__enter__()
            self.addCleanup(manager.__exit__, None, None, None)
        p = patch.object(release.subprocess, "run", side_effect=AssertionError("Real SteamCMD forbidden"))
        self.run = p.start()
        self.addCleanup(p.stop)
        p = patch("builtins.input", side_effect=AssertionError("Unexpected interactive prompt"))
        self.input = p.start()
        self.addCleanup(p.stop)

    def published(self):
        self.create.write_bytes(self.create.read_bytes().replace(b'"0"', b'"3850215322"', 1))

    def add_mod(self):
        create = self.root / "TE2_Qol_Create.vdf"
        update = self.root / "TE2_Qol_Update.vdf"
        create.write_bytes(self.create.read_bytes().replace(b'3850215322', b'0'))
        update.write_bytes(self.update.read_bytes())
        return create, update

    def upload(self):
        os.environ.update(STEAM_USERNAME="test-user", STEAM_PASSWORD="fake-password", STEAM_GUARD_CODE="fake-code")
        with patch.object(release.shutil, "which", return_value="mock-steamcmd.exe"), patch("builtins.input", return_value="2"):
            release.main(["TE2_AutoLoad"])

    def test_create_dry_run_has_no_other_output(self):
        before = {p: p.read_bytes() for p in self.root.iterdir()}
        release.main(["TE2_AutoLoad", "--dry-run"])
        self.assertEqual(before, {p: p.read_bytes() for p in self.root.iterdir()})
        self.assertIn("TE2_AutoLoad_Create.vdf", self.output.getvalue())
        self.run.assert_not_called()
        self.assertFalse((WORK / "work").exists())

    def test_published_selects_update_and_preserves_metadata(self):
        self.published()
        create = self.create.read_bytes()
        expected = self.update.read_bytes().replace(b'"0"', b'"3850215322"')
        for _ in range(2):
            release.main(["TE2_AutoLoad", "--dry-run"])
            self.assertEqual(self.update.read_bytes(), expected)
            self.assertEqual(self.create.read_bytes(), create)
        self.assertIn("TE2_AutoLoad_Update.vdf", self.output.getvalue())
        self.run.assert_not_called()

    def test_update_optional_fields_and_bom_crlf_survive(self):
        self.published()
        text = '// "publishedfileid" "999"\r\n"workshopitem"\r\n{\r\n "publishedfileid" "0"\r\n "title" "自定义标题"\r\n "description" "line one\r\n说明 \\"quoted\\""\r\n "previewfile" "custom.jpg"\r\n "visibility" "2"\r\n}\r\n'
        self.update.write_bytes(text.encode("utf-8-sig"))
        expected = self.update.read_bytes().replace(b'"publishedfileid" "0"', b'"publishedfileid" "3850215322"')
        release.main(["TE2_AutoLoad", "--dry-run"])
        self.assertEqual(self.update.read_bytes(), expected)

    def test_missing_vdf_is_not_generated(self):
        for path in (self.create, self.update):
            original = path.read_bytes()
            path.unlink()
            with self.assertRaises(FileNotFoundError):
                release.main(["TE2_AutoLoad", "--dry-run"])
            self.assertFalse(path.exists())
            path.write_bytes(original)
        self.run.assert_not_called()

    def test_missing_or_invalid_id_is_not_filled_in(self):
        for text in ('"workshopitem" { "title" "No ID" }',
                     '"workshopitem" { "publishedfileid" "0" "publishedfileid" "1" }',
                     '"workshopitem" { "publishedfileid" "-1" }',
                     '"workshopitem" { "publishedfileid" "18446744073709551616" }',
                     '"workshopitem" { "publishedfileid" "0" "title" "unfinished }'):
            with self.subTest(text=text):
                self.update.write_text(text, encoding="utf-8")
                before = self.update.read_bytes()
                with self.assertRaises(ValueError):
                    release.main(["TE2_AutoLoad", "--dry-run"])
                self.assertEqual(self.update.read_bytes(), before)
        self.run.assert_not_called()

    def test_invalid_mod_and_path_traversal_rejected(self):
        for argv in (["../TE2_AutoLoad"], ["pack"], ["init-steam"]):
            with self.subTest(argv=argv), self.assertRaises(SystemExit):
                release.main(argv)
        self.run.assert_not_called()

    def test_missing_credentials_do_not_launch_process(self):
        self.input.side_effect = ["2", "test-user", ""]
        with patch.object(release.shutil, "which", return_value=None), self.assertRaises(SystemExit):
            release.main(["TE2_AutoLoad"])
        self.run.assert_not_called()

    def test_create_writeback_is_used_by_next_upload(self):
        def create_item(*args, **kwargs):
            self.published()
        self.run.side_effect = create_item
        self.upload()
        self.assertIn(str(self.create), self.run.call_args.args[0])
        self.assertEqual(release.read_id(self.update)[0], 3850215322)
        self.run.side_effect = None
        self.upload()
        command = self.run.call_args.args[0]
        self.assertIn(str(self.update), command)
        self.assertNotIn(str(self.create), command)

    def test_id_is_retained_after_failed_upload(self):
        def fail_after_create(*args, **kwargs):
            self.published()
            raise subprocess.CalledProcessError(1, "mock-steamcmd")
        self.run.side_effect = fail_after_create
        with self.assertRaises(subprocess.CalledProcessError):
            self.upload()
        self.assertEqual(release.read_id(self.create)[0], 3850215322)
        self.assertEqual(release.read_id(self.update)[0], 3850215322)

    def test_upload_has_no_password_or_guard_arguments(self):
        self.published()
        self.run.side_effect = None
        self.upload()
        args, kwargs = self.run.call_args
        self.assertEqual(args[0], ["mock-steamcmd.exe", "+login", "test-user", "+workshop_build_item", str(self.update), "+quit"])
        self.assertNotIn("STEAM_PASSWORD", kwargs["env"])
        self.assertNotIn("STEAM_GUARD_CODE", kwargs["env"])
        self.assertEqual(kwargs["cwd"], WORK / "work/TE2_AutoLoad/upload")
        self.assertTrue(kwargs["check"])
        for option in ("stdin", "stdout", "stderr", "capture_output", "creationflags"):
            self.assertNotIn(option, kwargs)  # Keep login and logs in the Python terminal.
        self.assertFalse(list(self.root.glob("*.zip")))

    def test_interactive_selection_defaults_to_preview(self):
        self.input.side_effect = ["1", ""]
        release.main([])
        self.assertIn("1. TE2_AutoLoad", self.output.getvalue())
        self.assertIn("TE2_AutoLoad_Create.vdf", self.output.getvalue())
        self.run.assert_not_called()
        self.assertFalse((WORK / "work").exists())

    def test_interactive_cancel(self):
        before = self.update.read_bytes()
        self.input.side_effect = ["0"]
        release.main([])
        self.assertEqual(self.update.read_bytes(), before)
        self.run.assert_not_called()

    def test_interactive_invalid_choices_retry(self):
        self.input.side_effect = ["bad", "9", "1", "bad", "0"]
        release.main([])
        self.assertIn("编号无效", self.output.getvalue())
        self.assertIn("请选择 0、1 或 2", self.output.getvalue())
        self.run.assert_not_called()

    def test_interactive_no_vdf_reports_error(self):
        self.create.unlink()
        with self.assertRaises(SystemExit):
            release.main([])
        self.input.assert_not_called()
        self.run.assert_not_called()

    def test_interactive_missing_update_is_not_generated(self):
        self.update.unlink()
        self.input.side_effect = ["1"]
        with self.assertRaises(FileNotFoundError):
            release.main([])
        self.assertFalse(self.update.exists())
        self.run.assert_not_called()

    def test_interactive_upload_prompts_for_account_and_tool(self):
        self.input.side_effect = ["1", "2", "test-user", '"C:/Steam Tools/steamcmd.exe"']
        self.run.side_effect = None
        with patch.object(release.shutil, "which", side_effect=[None, "mock-steamcmd.exe"]) as which:
            release.main([])
        self.assertEqual(which.call_args.args[0], "C:/Steam Tools/steamcmd.exe")
        self.assertEqual(self.run.call_args.args[0][2], "test-user")
        self.assertIn(str(self.create), self.run.call_args.args[0])
        self.assertNotIn("STEAM_USERNAME", os.environ)

    def test_dry_run_can_select_mod_without_upload_prompt(self):
        self.input.side_effect = ["1"]
        release.main(["--dry-run"])
        self.assertEqual(self.input.call_count, 1)
        self.run.assert_not_called()

    def test_configured_username_skips_prompt_and_overrides_environment(self):
        with patch.object(release, "STEAM_USERNAME", " configured-user "):
            self.run.side_effect = None
            self.upload()
        self.assertEqual(self.run.call_args.args[0][2], "configured-user")
        self.input.assert_not_called()

    def test_batch_menu_deduplicates_and_uses_one_login_in_selection_order(self):
        self.published()
        qol_create, _ = self.add_mod()
        os.environ["STEAM_USERNAME"] = "test-user"
        self.run.side_effect = None
        for selection in ("2,1 2", "2 1 2", "2，1，2"):
            with self.subTest(selection=selection):
                self.run.reset_mock()
                self.input.side_effect = [selection, "2"]
                with patch.object(release.shutil, "which", return_value="mock-steamcmd.exe"):
                    release.main([])
                self.run.assert_called_once()
                self.assertEqual(self.run.call_args.args[0], ["mock-steamcmd.exe", "+login", "test-user",
                                 "+workshop_build_item", str(qol_create),
                                 "+workshop_build_item", str(self.update), "+quit"])
                self.assertEqual(self.run.call_args.kwargs["cwd"], WORK / "work/CrossMod/steam-upload")

    def test_batch_cli_dry_run_has_no_prompts_or_process(self):
        self.add_mod()
        release.main(["TE2_AutoLoad", "TE2_Qol", "TE2_AutoLoad", "--dry-run"])
        self.assertEqual(self.output.getvalue().count("publishedfileid="), 2)
        self.input.assert_not_called()
        self.run.assert_not_called()

    def test_batch_rejects_mixed_invalid_selection_and_allows_retry(self):
        self.add_mod()
        self.input.side_effect = ["1,0", "1,99", "1 bad", "1 2", ""]
        release.main([])
        self.assertEqual(self.output.getvalue().count("编号无效"), 3)
        self.assertEqual(self.output.getvalue().count("publishedfileid="), 2)
        self.run.assert_not_called()

    def test_batch_missing_vdf_blocks_whole_upload(self):
        _, update = self.add_mod()
        update.unlink()
        self.input.side_effect = ["1 2"]
        with self.assertRaises(FileNotFoundError):
            release.main([])
        self.run.assert_not_called()
        self.assertFalse(update.exists())

    def test_batch_failed_upload_syncs_all_returned_ids(self):
        qol_create, qol_update = self.add_mod()
        os.environ["STEAM_USERNAME"] = "test-user"
        self.input.side_effect = ["1 2", "2"]
        def fail_after_creating(*args, **kwargs):
            self.published()
            qol_create.write_bytes(qol_create.read_bytes().replace(b'"0"', b'"123456"', 1))
            raise subprocess.CalledProcessError(1, "mock-steamcmd")
        self.run.side_effect = fail_after_creating
        with patch.object(release.shutil, "which", return_value="mock-steamcmd.exe"), self.assertRaises(subprocess.CalledProcessError):
            release.main([])
        self.run.assert_called_once()
        self.assertEqual(release.read_id(self.update)[0], 3850215322)
        self.assertEqual(release.read_id(qol_update)[0], 123456)


if __name__ == "__main__":
    unittest.main()
